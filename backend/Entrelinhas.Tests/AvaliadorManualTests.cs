using Entrelinhas.Api.Data;
using Entrelinhas.Api.Models;
using Entrelinhas.Api.Services.Chatbot;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Entrelinhas.Tests;

public class AvaliadorManualTests : IDisposable
{
    private const string ModeloAvaliado = "teste:v9";
    private const string Lixo = "isso não é json";
    private const string ForaDoTema = "{\"tipo\":\"fora_do_tema\",\"resposta\":\"Eu ajudo com livros da Entrelinhas. Quer uma indicação?\",\"livros\":[],\"criterios\":{}}";
    private const string Premissa = "{\"tipo\":\"premissa_inviavel\",\"resposta\":\"Ler dentro de uma geladeira não é possível. Posso indicar outra leitura?\",\"livros\":[],\"criterios\":{}}";
    private const string PremissaComLivro = "{\"tipo\":\"premissa_inviavel\",\"resposta\":\"Não dá, mas leia {{livro:1}}.\",\"livros\":[1],\"criterios\":{}}";

    private readonly List<string> _temporarios = new();

    public void Dispose()
    {
        foreach (var t in _temporarios)
        {
            if (File.Exists(t)) File.Delete(t);
            if (Directory.Exists(t)) Directory.Delete(t, recursive: true);
        }
    }

    // Ollama falso: a resposta depende da pergunta e da temperatura (0,2 = 1ª tentativa, 0,0 = nova tentativa)
    private sealed class OllamaFalso : IOllamaClient
    {
        private readonly Func<string, double, string> _responder;
        public List<(string Modelo, double Temperatura)> Chamadas { get; } = new();

        public OllamaFalso(Func<string, double, string> responder) => _responder = responder;

        public Task<string> ConversarAsync(string modelo, IReadOnlyList<MensagemPrompt> mensagens, double temperatura, CancellationToken ct = default)
        {
            Chamadas.Add((modelo, temperatura));
            var pergunta = mensagens[1].Content.Split('\n').Last()["Pergunta: ".Length..];
            var candidato = mensagens[1].Content.Split('\n').FirstOrDefault(l => l.StartsWith("- id ") && l.Contains("sinopse:"));
            var resposta = _responder(pergunta, temperatura);
            // "RECOMENDA" = indicar o 1º candidato que o modelo recebeu
            return Task.FromResult(resposta == "RECOMENDA"
                ? $"{{\"tipo\":\"recomendacao\",\"resposta\":\"Sugiro {{{{livro:{candidato!.Split(' ')[2]}}}}}.\",\"livros\":[{candidato.Split(' ')[2]}],\"criterios\":{{}}}}"
                : resposta);
        }
    }

    private async Task<ApplicationDbContext> Banco()
    {
        var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        await new ChatbotSeeder(db).ExecutarAsync();
        db.VersoesModelo.Add(new VersaoModelo { Nome = "entrelinhas-rec:v1", Ativa = true, Aprovada = true, DataCriacao = DateTime.UtcNow, HashDataset = "x" });
        await db.SaveChangesAsync();
        return db;
    }

    private string Csv(params string[] linhas)
    {
        var arquivo = Path.Combine(Path.GetTempPath(), $"avaliacao-teste-{Guid.NewGuid()}.csv");
        _temporarios.Add(arquivo);
        File.WriteAllText(arquivo, string.Join("\n", new[] { AvaliacaoManual.Cabecalho }.Concat(linhas)) + "\n");
        return arquivo;
    }

    private static async Task<(IReadOnlyList<LinhaAvaliacao> Linhas, OllamaFalso Ollama)> Avaliar(
        ApplicationDbContext db, string csv, Func<string, double, string> responder, string modelo = ModeloAvaliado)
    {
        var ollama = new OllamaFalso(responder);
        var linhas = await new AvaliadorManual(db, new CandidatosService(db), ollama).AvaliarAsync(csv, modelo);
        return (linhas, ollama);
    }

    // (1)
    [Fact]
    public async Task NaoGravaNadaNoBanco()
    {
        var db = await Banco();
        var logsAntes = db.LogsOperacao.Count();
        var csv = Csv("S001;Quanto custa um iPhone?;fora_do_tema", "S002;Quero ler dentro de uma geladeira.;premissa_inviavel");

        await Avaliar(db, csv, (_, _) => ForaDoTema);

        Assert.Empty(db.MensagensChat.ToList());
        Assert.Empty(db.FeedbacksResposta.ToList());
        Assert.Equal(logsAntes, db.LogsOperacao.Count());
        Assert.False(db.ChangeTracker.HasChanges());
    }

    // (2)
    [Fact]
    public async Task UsaOModeloInformadoENaoOAtivo()
    {
        var db = await Banco();

        var (_, ollama) = await Avaliar(db, Csv("S001;Quanto custa um iPhone?;fora_do_tema"), (_, _) => Lixo);

        Assert.Equal(2, ollama.Chamadas.Count);
        Assert.All(ollama.Chamadas, c => Assert.Equal(ModeloAvaliado, c.Modelo));
        Assert.Equal(new[] { 0.2, 0.0 }, ollama.Chamadas.Select(c => c.Temperatura)); // mesmas temperaturas do chat
    }

    // (3)
    [Fact]
    public async Task SaidaValidaContaComoValidaNa1aTentativa()
    {
        var (linhas, _) = await Avaliar(await Banco(), Csv("S001;Qual livro você me recomenda hoje?;recomendacao"), (_, _) => "RECOMENDA");

        var l = Assert.Single(linhas);
        Assert.True(l.Valido1aTentativa);
        Assert.True(l.ValidoFinal);
        Assert.True(l.JsonValido);
        Assert.True(l.TipoCorreto);
        Assert.Equal(1, l.Tentativas);
        Assert.Equal("", l.MotivoFalha);
        Assert.Single(l.Livros);
        Assert.True(l.CriteriosOk);
        Assert.StartsWith("Sugiro ", l.Texto);
    }

    // (4)
    [Fact]
    public async Task InvalidaSeguidaDeValidaContaComoValidoFinalComDuasTentativas()
    {
        var (linhas, _) = await Avaliar(await Banco(), Csv("S002;Quanto custa um iPhone?;fora_do_tema"),
            (_, temperatura) => temperatura > 0 ? Lixo : ForaDoTema);

        var l = Assert.Single(linhas);
        Assert.False(l.Valido1aTentativa);
        Assert.True(l.ValidoFinal);
        Assert.Equal(2, l.Tentativas);
        Assert.StartsWith("R1:", l.MotivoFalha); // a falha da 1ª tentativa
        Assert.True(l.JsonValido);
        Assert.Equal("fora_do_tema", l.TipoObtido);
    }

    // (5)
    [Fact]
    public async Task DuasInvalidasDaoAMensagemAmigavel()
    {
        var (linhas, _) = await Avaliar(await Banco(), Csv("S001;Quero ler dentro de uma geladeira.;premissa_inviavel"), (_, _) => PremissaComLivro);

        var l = Assert.Single(linhas);
        Assert.Equal(ChatService.MensagemPadraoFalha, l.Texto);
        Assert.False(l.ValidoFinal);
        Assert.Equal(2, l.Tentativas);
        Assert.StartsWith("R5:", l.MotivoFalha);  // premissa_inviavel não aceita livros
        Assert.Equal("premissa_inviavel", l.TipoObtido); // tipo da última saída parseável
        Assert.True(l.TipoCorreto);
        Assert.Equal(false, l.PremissaLivrosVazio);
        Assert.Empty(l.Livros);
    }

    // (6)
    [Fact]
    public async Task MetricasEResumoBatemComOCsv()
    {
        var csv = Csv(
            "S001;Qual livro você me recomenda hoje?;recomendacao",   // válida na 1ª
            "S002;Quanto custa um iPhone?;fora_do_tema",              // válida na nova tentativa
            "S001;Quero ler dentro de uma geladeira.;premissa_inviavel", // válida na 1ª, livros []
            "S002;Quero um livro de aventura.;sem_resultados");       // inválida nas duas (tipo errado e não é JSON)
        var (linhas, _) = await Avaliar(await Banco(), csv, (pergunta, temperatura) => pergunta switch
        {
            "Qual livro você me recomenda hoje?" => "RECOMENDA",
            "Quanto custa um iPhone?" => temperatura > 0 ? Lixo : ForaDoTema,
            "Quero ler dentro de uma geladeira." => Premissa,
            _ => Lixo
        });
        var resumo = AvaliadorManual.Resumir(ModeloAvaliado, linhas, DateTime.UtcNow);
        var pasta = Path.Combine(Path.GetTempPath(), $"avaliacao-saida-{Guid.NewGuid()}");
        _temporarios.Add(pasta);

        var (arquivoCsv, arquivoResumo) = await AvaliadorManual.GravarAsync(pasta, ModeloAvaliado, linhas, resumo);

        Assert.Equal(Path.Combine(pasta, "avaliacao-teste-v9.csv"), arquivoCsv);   // ":" vira "-"
        Assert.Equal(Path.Combine(pasta, "resumo-teste-v9.json"), arquivoResumo);
        var g = AvaliadorManual.LerResumo(arquivoResumo).Geral;
        // total, json, 1ª, final, recuperado, tipo correto, recomendação esperada ok, premissa livros [], tempo, conferência
        Assert.Equal(new MetricasAvaliacao(4, 75, 50, 75, 25, 75, 100, 100, g.TempoMedioMs, 100), g);

        // O resumo é recalculável a partir do CSV gravado
        var linhasCsv = File.ReadAllLines(arquivoCsv).Skip(1).Select(l => l.Split(';')).ToList();
        Assert.Equal(AvaliadorManual.CabecalhoCsv, File.ReadAllLines(arquivoCsv)[0].TrimStart('﻿'));
        Assert.Equal(g.Total, linhasCsv.Count);
        double Pct(int coluna) => Math.Round(100.0 * linhasCsv.Count(c => c[coluna] == "sim") / linhasCsv.Count, 1);
        Assert.Equal(g.PctTipoCorreto, Pct(4));
        Assert.Equal(g.PctJsonValido, Pct(5));
        Assert.Equal(g.PctValido1aTentativa, Pct(6));
        Assert.Equal(g.PctValidoFinal, Pct(7));
        Assert.Equal(g.TempoMedioMs, Math.Round(linhasCsv.Average(c => long.Parse(c[12])), 1));

        var porTipo = AvaliadorManual.LerResumo(arquivoResumo).PorTipoEsperado;
        Assert.Equal(new[] { "fora_do_tema", "premissa_inviavel", "recomendacao", "sem_resultados" }, porTipo.Keys);
        Assert.Equal(0, porTipo["sem_resultados"].PctValidoFinal);
        Assert.Equal(100, porTipo["fora_do_tema"].PctRecuperadoNaNovaTentativa);
    }

    // (7)
    [Fact]
    public void ComparacaoCalculaAsDiferencas()
    {
        MetricasAvaliacao M(double final, double tempo, double? recomendacaoOk) =>
            new(40, 90, 50, final, final - 50, 70, recomendacaoOk, null, tempo, 100);
        var v1 = new ResumoAvaliacao("entrelinhas-rec:v1", DateTime.UtcNow, M(60, 900, 40),
            new Dictionary<string, MetricasAvaliacao> { ["sem_resultados"] = M(20, 900, null), ["recomendacao"] = M(70, 900, 40) });
        var v2 = new ResumoAvaliacao("entrelinhas-rec:v2", DateTime.UtcNow, M(75, 600, 65),
            new Dictionary<string, MetricasAvaliacao> { ["sem_resultados"] = M(55, 600, null), ["recomendacao"] = M(80, 600, 65) });

        var tabela = ComparadorAvaliacao.Tabela(new[] { v1, v2 });

        Assert.Equal(15, ComparadorAvaliacao.Diferenca(new double?[] { 60, 70, 75 }));
        Assert.Null(ComparadorAvaliacao.Diferenca(new double?[] { null, 75 }));
        Assert.Contains("| Métrica | entrelinhas-rec:v1 | entrelinhas-rec:v2 | Diferença (última − primeira) |", tabela);
        Assert.Contains("| Válido com a nova tentativa (%) | 60 | 75 | +15 pp |", tabela);
        Assert.Contains("| Tempo médio (ms) | 900 | 600 | -300 ms |", tabela);
        Assert.Contains("| sem_resultados: válido com a nova tentativa (%) | 20 | 55 | +35 pp |", tabela);
        Assert.Contains("| premissa_inviavel com livros vazio (%) | – | – | – |", tabela);
        Assert.Contains("| Recomendação esperada → recomendação válida (%) | 40 | 65 | +25 pp |", tabela);
        Assert.Contains("| recomendacao: recomendação válida (%) | 40 | 65 | +25 pp |", tabela);
        Assert.DoesNotContain("sem_resultados: recomendação válida", tabela); // não se aplica: a linha não aparece

        // A conferência do guardrail sai do destaque: é a última linha, com o novo nome
        var ultima = tabela.TrimEnd('\n').Split('\n').Last();
        Assert.Equal("| Conferência do guardrail (100% por construção) | 100 | 100 | 0 pp |", ultima);
        Assert.DoesNotContain("satisfazem os critérios", tabela);

        Assert.Throws<InvalidOperationException>(() => ComparadorAvaliacao.Tabela(new[] { v1 }));
    }

    [Fact]
    public async Task RecomendacaoEsperadaOkSoContaRecomendacaoValida()
    {
        var csv = Csv(
            "S001;Qual livro você me recomenda hoje?;recomendacao",   // recomendação válida
            "S002;Me indica um livro?;recomendacao",                  // responde fora_do_tema (válido, tipo errado)
            "S001;Algo bom para ler?;recomendacao",                   // não é JSON nas duas tentativas
            "S002;Quanto custa um iPhone?;fora_do_tema");             // não entra na métrica
        var (linhas, _) = await Avaliar(await Banco(), csv, (pergunta, _) => pergunta switch
        {
            "Qual livro você me recomenda hoje?" => "RECOMENDA",
            "Algo bom para ler?" => Lixo,
            _ => ForaDoTema
        });

        var resumo = AvaliadorManual.Resumir(ModeloAvaliado, linhas, DateTime.UtcNow);

        Assert.Equal(33.3, resumo.Geral.PctRecomendacaoEsperadaOk);
        Assert.Equal(33.3, resumo.PorTipoEsperado["recomendacao"].PctRecomendacaoEsperadaOk);
        Assert.Null(resumo.PorTipoEsperado["fora_do_tema"].PctRecomendacaoEsperadaOk);
        Assert.Equal(100, resumo.Geral.PctConferenciaGuardrail100PorConstrucao);
    }

    // (8)
    [Theory]
    [InlineData("S003")]
    [InlineData("S010")]
    public async Task ClienteForaDeS001ES002EhRecusado(string cliente)
    {
        var db = await Banco();
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Avaliar(db, Csv($"{cliente};Quanto custa um iPhone?;fora_do_tema"), (_, _) => ForaDoTema));

        Assert.Contains("S001 ou S002", ex.Message);
    }
}
