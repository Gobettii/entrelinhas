using System.Text.Json;
using Entrelinhas.Api.Data;
using Entrelinhas.Api.Models;
using Entrelinhas.Api.Services.Chatbot;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace Entrelinhas.Tests;

public class FeedbackExportadorTests
{
    private const string Segredo = "segredo-de-teste";
    private static readonly IReadOnlySet<string> Apresentacao = ChatbotSeedDados.ClientesDaApresentacao.ToHashSet();
    private static readonly DateTime Agora = new(2026, 11, 21, 12, 0, 0, DateTimeKind.Utc);

    private const string SaidaOk =
        "{\"tipo\":\"recomendacao\",\"resposta\":\"Sugiro {{livro:1}}.\",\"livros\":[1],\"criterios\":{}}";

    private static string Contexto(string cliente, string pergunta) => ChatService.SerializarContexto(new[]
    {
        new MensagemPrompt("system", PromptBuilder.MensagemSistema),
        new MensagemPrompt("user", $"Cliente: {cliente}\nPreferências: nenhuma\nHistórico de compras: nenhum\nPergunta: {pergunta}")
    });

    private static int _proximoId;

    private static RegistroFeedback R(
        string cliente = "S003", string pergunta = "Qual livro você me indica?", string resposta = "Sugiro O Hobbit, de J.R.R. Tolkien.",
        bool util = true, string? validacao = "ok", string? contexto = null, string? saida = SaidaOk, string? versao = null)
    {
        var id = Interlocked.Increment(ref _proximoId);
        return new RegistroFeedback(id, id, cliente, versao, util, "recomendacao", pergunta, resposta,
            contexto ?? Contexto(cliente, pergunta), saida, validacao);
    }

    private static ClassificacaoFeedback C(params RegistroFeedback[] r) => FeedbackExportador.Classificar(r, Apresentacao);

    private static void Excluida(string motivo, RegistroFeedback r)
    {
        var c = C(r);
        Assert.Empty(c.Elegiveis);
        Assert.Equal(motivo, c.MotivoPorFeedback[r.FeedbackId]);
        Assert.Equal(1, c.Exclusoes[motivo]);
    }

    // ---------- Elegibilidade ----------

    [Fact]
    public void UtilValidaSemDadoPessoalEhElegivel()
    {
        var r = R();
        var c = C(r);

        Assert.Equal(r, Assert.Single(c.Elegiveis));
        Assert.All(c.Exclusoes.Values, v => Assert.Equal(0, v));
    }

    [Fact]
    public void NaoUtilVaiParaOOutroGrupoENaoContaComoExclusao()
    {
        var r = R(util: false);
        var c = C(r);

        Assert.Empty(c.Elegiveis);
        Assert.Equal(r, Assert.Single(c.NaoUteis));
        Assert.Empty(c.MotivoPorFeedback);
    }

    [Theory]
    [InlineData("S001")]
    [InlineData("S002")]
    public void ClienteDaApresentacaoNuncaEntra(string cliente) => Excluida(FeedbackExportador.MotivoApresentacao, R(cliente: cliente));

    [Fact]
    public void ValidacaoDiferenteDeOkEhExcluida() => Excluida(FeedbackExportador.MotivoValidacao, R(validacao: "R10: título escrito fora de marcador"));

    [Fact]
    public void SemContextoEhExcluido() => Excluida(FeedbackExportador.MotivoSemContexto, R(contexto: ""));

    [Fact]
    public void SemSaidaBrutaEhExcluido() => Excluida(FeedbackExportador.MotivoSemContexto, R(saida: null));

    [Fact]
    public void SaidaBrutaComTipoDiferenteDoGravadoEhExcluida() =>
        Excluida(FeedbackExportador.MotivoSemContexto, R(saida: SaidaOk.Replace("recomendacao", "duvida")));

    // Segunda camada (Q1): dado cru que tenha escapado da máscara
    [Theory]
    [InlineData("Me indica um livro? meu e-mail é ana@exemplo.com", "Sugiro O Hobbit.")]
    [InlineData("Me indica um livro?", "Pode me ligar no (11) 91234-5678.")]
    [InlineData("Meu cpf é 123.456.789-09, me indica um livro?", "Sugiro O Hobbit.")]
    public void DadoPessoalCruNaPerguntaOuNaRespostaEhExcluido(string pergunta, string resposta) =>
        Excluida(FeedbackExportador.MotivoDadoPessoal, R(pergunta: pergunta, resposta: resposta));

    // Primeira camada já aplicada: a marca da máscara também tira o exemplo do treino
    [Fact]
    public void PerguntaComMarcaDeDadoRemovidoEhExcluida() =>
        Excluida(FeedbackExportador.MotivoDadoPessoal, R(pergunta: $"Me indica um livro? Meu e-mail é {MascaradorDados.Marcacao}."));

    [Fact]
    public void DuplicataDoMesmoPromptEhExcluidaEFicaAPrimeira()
    {
        var primeira = R(pergunta: "Me indica um livro de terror?");
        var segunda = R(pergunta: "Me indica um livro de terror?");
        var outroCliente = R(cliente: "S004", pergunta: "Me indica um livro de terror?"); // outro prompt: não é duplicata

        var c = C(segunda, outroCliente, primeira);

        Assert.Equal(new[] { primeira.FeedbackId, outroCliente.FeedbackId }, c.Elegiveis.Select(e => e.FeedbackId).OrderBy(x => x));
        Assert.Equal(FeedbackExportador.MotivoDuplicata, c.MotivoPorFeedback[segunda.FeedbackId]);
    }

    [Fact]
    public void CadaExclusaoContaUmSoMotivoNaOrdemDoContrato()
    {
        // Apresentação + validação + dado pessoal: conta só o primeiro
        var r = R(cliente: "S001", validacao: "R7", pergunta: "email a@b.com");
        var c = C(r);

        Assert.Equal(FeedbackExportador.MotivoApresentacao, c.MotivoPorFeedback[r.FeedbackId]);
        Assert.Equal(1, c.Exclusoes.Values.Sum());
    }

    // ---------- Arquivos ----------

    [Fact]
    public async Task Exportar_GravaRevisaoNaoUtilEResumoCoerentes()
    {
        var elegivel = R(versao: "entrelinhas-rec:v1");
        var registros = new[] { elegivel, R(util: false), R(cliente: "S002"), R(pergunta: "fone (11) 98888-7777") };
        var pasta = Path.Combine(Path.GetTempPath(), "entrelinhas-feedback-teste-" + Guid.NewGuid());

        try
        {
            var resumo = await FeedbackExportador.ExportarAsync(registros, pasta, Apresentacao, Segredo, Agora);

            var revisao = File.ReadAllLines(Path.Combine(pasta, FeedbackExportador.ArquivoRevisao));
            var naoUtil = File.ReadAllLines(Path.Combine(pasta, FeedbackExportador.ArquivoNaoUtil));
            Assert.Equal(resumo.Elegiveis, revisao.Length);
            Assert.Equal(resumo.NaoUteis, naoUtil.Length);
            Assert.Equal(4, resumo.TotalAvaliacoes);
            Assert.Equal(3, resumo.Uteis);
            Assert.Equal(resumo.Uteis, resumo.Elegiveis + resumo.Exclusoes.Values.Sum());
            Assert.Equal(1, resumo.Exclusoes[FeedbackExportador.MotivoApresentacao]);
            Assert.Equal(1, resumo.Exclusoes[FeedbackExportador.MotivoDadoPessoal]);

            using var linha = JsonDocument.Parse(Assert.Single(revisao));
            var raiz = linha.RootElement;
            Assert.Equal(elegivel.FeedbackId, raiz.GetProperty("feedbackId").GetInt32());
            Assert.Equal(DatasetExportador.Pseudonimo(Segredo, "S003"), raiz.GetProperty("clientePseudonimo").GetString());
            Assert.Equal("entrelinhas-rec:v1", raiz.GetProperty("versaoModelo").GetString());
            Assert.False(raiz.GetProperty("aprovado").GetBoolean());
            Assert.Equal("", raiz.GetProperty("revisor").GetString());
            Assert.Equal("", raiz.GetProperty("observacao").GetString());
            var mensagens = raiz.GetProperty("messages").EnumerateArray().ToList();
            Assert.Equal(new[] { "system", "user", "assistant" }, mensagens.Select(m => m.GetProperty("role").GetString()));
            Assert.Equal(SaidaOk, mensagens[2].GetProperty("content").GetString()); // assistant = SaidaBruta exata
            Assert.DoesNotContain("S003\"", Assert.Single(revisao).Replace("Cliente: S003", "")); // código só dentro do prompt

            var textoResumo = File.ReadAllText(Path.Combine(pasta, FeedbackExportador.ArquivoResumo));
            Assert.Contains("\"elegiveis\": 1", textoResumo);
        }
        finally
        {
            if (Directory.Exists(pasta)) Directory.Delete(pasta, recursive: true);
        }
    }

    [Fact]
    public async Task Exportar_NaoUtilSemVersaoUsaSemModelo()
    {
        var pasta = Path.Combine(Path.GetTempPath(), "entrelinhas-feedback-teste-" + Guid.NewGuid());
        try
        {
            await FeedbackExportador.ExportarAsync(new[] { R(util: false) }, pasta, Apresentacao, Segredo, Agora);

            using var linha = JsonDocument.Parse(File.ReadAllLines(Path.Combine(pasta, FeedbackExportador.ArquivoNaoUtil)).Single());
            Assert.Equal(FeedbackExportador.SemModelo, linha.RootElement.GetProperty("versaoModelo").GetString());
            Assert.False(linha.RootElement.TryGetProperty("aprovado", out _));
        }
        finally
        {
            if (Directory.Exists(pasta)) Directory.Delete(pasta, recursive: true);
        }
    }

    // ---------- Seed + exportação (o caminho real) ----------

    [Fact]
    public async Task SeedMaisExportacao_ExcluemExatamenteOsCasosPlantados()
    {
        var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        await new ChatbotSeeder(db).ExecutarAsync();
        var seed = await new FeedbackSeeder(db).ExecutarAsync(Agora);
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Dataset:Segredo"] = Segredo }).Build();
        var pasta = Path.Combine(Path.GetTempPath(), "entrelinhas-feedback-teste-" + Guid.NewGuid());

        try
        {
            var resumo = await new FeedbackService(db, config).ExportarAsync(pasta);

            Assert.Equal(seed.Avaliacoes, resumo.TotalAvaliacoes);
            Assert.Equal(seed.Uteis, resumo.Uteis);
            Assert.Equal(seed.NaoUteis, resumo.NaoUteis);
            Assert.Equal(2, resumo.Exclusoes[FeedbackExportador.MotivoDadoPessoal]);
            Assert.Equal(1, resumo.Exclusoes[FeedbackExportador.MotivoDuplicata]);
            Assert.Equal(0, resumo.Exclusoes[FeedbackExportador.MotivoApresentacao]);
            Assert.Equal(0, resumo.Exclusoes[FeedbackExportador.MotivoValidacao]);
            Assert.Equal(0, resumo.Exclusoes[FeedbackExportador.MotivoSemContexto]);
            Assert.Equal(seed.Uteis - 3, resumo.Elegiveis);
            Assert.Equal(resumo.Elegiveis, File.ReadAllLines(Path.Combine(pasta, FeedbackExportador.ArquivoRevisao)).Length);
            Assert.Equal(resumo.NaoUteis, File.ReadAllLines(Path.Combine(pasta, FeedbackExportador.ArquivoNaoUtil)).Length);

            // Nada da pasta de saída tem o marcador nem dado cru nas perguntas elegíveis
            foreach (var l in File.ReadAllLines(Path.Combine(pasta, FeedbackExportador.ArquivoRevisao)))
            {
                using var doc = JsonDocument.Parse(l);
                Assert.False(FeedbackExportador.TemDadoPessoal(doc.RootElement.GetProperty("pergunta").GetString()));
            }
        }
        finally
        {
            if (Directory.Exists(pasta)) Directory.Delete(pasta, recursive: true);
        }
    }
}
