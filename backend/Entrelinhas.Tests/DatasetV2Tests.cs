using System.Text.Json;
using Entrelinhas.Api.Models;
using Entrelinhas.Api.Services.Chatbot;
using Xunit;

namespace Entrelinhas.Tests;

public class DatasetV2Tests : IDisposable
{
    private static readonly DateTime GeradoV1 = new(2026, 11, 21, 4, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime GeradoV2 = new(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);

    private readonly List<string> _pastas = new();
    private readonly List<LivroResumo> _catalogo;
    private readonly List<ClienteTreino> _clientes;
    private readonly Dictionary<int, int> _vendidos;
    private readonly DatasetAnterior _v1;

    public DatasetV2Tests()
    {
        (_catalogo, _clientes, _vendidos) = CenarioDataset.Criar();
        var pastaV1 = Pasta("v1");
        var opcoes = CenarioDataset.Opcoes();
        DatasetExportador.ExportarAsync(GeradorDataset.Gerar(_catalogo, _clientes, _vendidos, opcoes), _clientes, pastaV1, opcoes,
            CenarioDataset.Segredo, GeradoV1).GetAwaiter().GetResult();
        _v1 = DatasetV2.LerAnterior(pastaV1);
    }

    public void Dispose()
    {
        foreach (var p in _pastas.Where(Directory.Exists)) Directory.Delete(p, recursive: true);
    }

    private string Pasta(string nome)
    {
        var p = CenarioDataset.PastaTemporaria(nome);
        _pastas.Add(p);
        return p;
    }

    // S003 compra um livro novo depois do v1 (o que o --seed-vendas-v2 faz no banco)
    private List<ClienteTreino> ComVendaNova()
    {
        var s003 = _clientes.Single(c => c.Codigo == "S003");
        var comprados = s003.Compras.Select(c => c.Livro.Id).ToHashSet();
        var novo = _catalogo.First(l => l.Disponivel && !comprados.Contains(l.Id) && l.Categoria == "Romance");
        var compras = s003.Compras.Append(new CompraHistorico(novo, GeradoV1.AddDays(2))).ToList();
        return _clientes.Select(c => c.Codigo == "S003" ? c with { Compras = compras } : c).ToList();
    }

    private ResultadoDatasetV2 V2(
        List<ClienteTreino>? clientes = null,
        IReadOnlyDictionary<int, int>? vendidos = null,
        IReadOnlyList<FeedbackRevisado>? feedback = null,
        OpcoesDataset? opcoes = null,
        DateTime? gerado = null)
    {
        clientes ??= _clientes;
        vendidos ??= _vendidos; // congelado: as vendas até o v1
        opcoes ??= CenarioDataset.Opcoes();
        var compras = clientes.SelectMany(c => c.Compras).ToList();
        return DatasetV2.Combinar(_v1, opcoes,
            GeradorDataset.Gerar(_catalogo, clientes, vendidos, opcoes),
            GeradorDataset.GerarGenerosInexistentes(_catalogo, clientes, vendidos, opcoes),
            feedback ?? Array.Empty<FeedbackRevisado>(),
            CenarioDataset.Segredo, compras.Count, compras.Count(c => c.DataCompra > _v1.GeradoEmUtc), gerado ?? GeradoV2);
    }

    // Feedback real: uma resposta do mesmo gerador, para o banco Variado (perguntas diferentes do v1)
    private FeedbackRevisado Feedback(int id, string cliente = "S004", bool? aprovado = true, string? revisor = "Matheus",
        Func<string, string>? ajustar = null, string? pseudonimo = null)
    {
        var c = _clientes.Single(x => x.Codigo == cliente);
        var e = GeradorDataset.Responder(TipoPergunta.ForaDoTema, _catalogo, c, c.Compras, _vendidos,
            new Random(id), FeedbackSeedDados.Variado, ajustar)!;
        return new FeedbackRevisado(id, pseudonimo ?? DatasetExportador.Pseudonimo(CenarioDataset.Segredo, cliente), aprovado, revisor,
            e.Contexto.Pergunta, e.Validacao.TextoFinal, PromptBuilder.MontarComResposta(e.Contexto, e.RespostaJson));
    }

    private static List<string> Linhas(string texto) => texto.Split('\n').Where(l => l.Length > 0).ToList();

    private static string ClienteDaLinha(string linha)
    {
        using var doc = JsonDocument.Parse(linha);
        return doc.RootElement.GetProperty("messages")[1].GetProperty("content").GetString()!.Split('\n')[0]["Cliente: ".Length..];
    }

    // ---------- Herança e integridade ----------

    [Fact]
    public void V2_ComecaComTodasAsLinhasDoV1NaOrdemESemAlteracao()
    {
        var r = V2(ComVendaNova());

        Assert.StartsWith(_v1.TreinoTexto, r.TreinoTexto, StringComparison.Ordinal);
        Assert.Equal(_v1.LinhasTreino, Linhas(r.TreinoTexto).Take(_v1.TotalTreino));
        Assert.Equal(_v1.TotalTreino, r.Manifesto.ExemplosHerdados);
        Assert.Equal(new AnteriorManifesto(_v1.HashTreino, _v1.TotalTreino), r.Manifesto.Anterior);
        Assert.Equal("0e6514762135bb2f82fe01d01c64b3fe946f80caf93e1303a39b7affe907658c", _v1.HashTreino);
    }

    [Fact]
    public void V2_HerdadosMaisNovosIgualAoTotalEContagensBatem()
    {
        var r = V2(ComVendaNova(), feedback: new[] { Feedback(1) });
        var m = r.Manifesto;

        Assert.Equal(Linhas(r.TreinoTexto).Count, m.TotalTreino);
        Assert.Equal(m.TotalTreino, m.ExemplosHerdados + m.ExemplosNovos);
        Assert.Equal(m.ExemplosNovos, m.NovosPorOrigem.RegeneradosDoBanco + m.NovosPorOrigem.GenerosInexistentes + m.NovosPorOrigem.Feedback);
        Assert.Equal(1, m.NovosPorOrigem.Feedback);
        Assert.Equal(1, m.ComprasNovas);
        Assert.Equal(m.TotalTreino + m.TotalAvaliacao, m.PorTipo.Values.Sum());
        Assert.Equal(m.TotalTreino + m.TotalAvaliacao, m.PorCliente.Values.Sum());
        Assert.Equal(DatasetExportador.HashSha256(r.TreinoTexto), m.HashTreino);
    }

    [Fact]
    public void V2_HashEhEstavelParaAMesmaEntrada()
    {
        Assert.Equal(V2(ComVendaNova()).Manifesto.HashTreino, V2(ComVendaNova(), gerado: GeradoV2.AddDays(1)).Manifesto.HashTreino);
    }

    [Fact]
    public void V2_AvaliacaoEhACopiaExataDoV1()
    {
        Assert.Equal(_v1.AvaliacaoTexto, V2(ComVendaNova()).AvaliacaoTexto);
    }

    [Fact]
    public void V2_AnteriorAdulteradoEhRecusado()
    {
        var pasta = Pasta("adulterado");
        Directory.CreateDirectory(pasta);
        foreach (var arquivo in Directory.GetFiles(_v1.Pasta)) File.Copy(arquivo, Path.Combine(pasta, Path.GetFileName(arquivo)));
        var treino = Path.Combine(pasta, DatasetExportador.ArquivoTreino);
        File.WriteAllText(treino, File.ReadAllText(treino).Replace("Fantasia", "Fantasya"));

        var ex = Assert.Throws<InvalidOperationException>(() => DatasetV2.LerAnterior(pasta));
        Assert.Contains("HashTreino", ex.Message);
    }

    [Fact]
    public void V2_SementeDiferenteDaAnteriorEhRecusada()
    {
        Assert.Throws<InvalidOperationException>(() => V2(opcoes: CenarioDataset.Opcoes(semente: 7)));
    }

    // ---------- Regenerados do banco (vendas e perfil) ----------

    [Fact]
    public void V2_SemVendaNovaENomesmoCatalogoNaoRegeneraNada()
    {
        var r = V2();

        Assert.Equal(0, r.Manifesto.NovosPorOrigem.RegeneradosDoBanco);
    }

    [Fact]
    public void V2_SemCongelarAPopularidadeOsPontosAntigosMudariam()
    {
        // Mesmas compras de cada cliente, só a popularidade da loja diferente: é por isso que ela é congelada
        var outraPopularidade = _vendidos.ToDictionary(v => v.Key, v => v.Value);
        foreach (var livro in _catalogo.Where(l => l.Categoria == "Romance")) outraPopularidade[livro.Id] = outraPopularidade.GetValueOrDefault(livro.Id) + 10;

        var r = V2(vendidos: outraPopularidade);

        Assert.True(r.Manifesto.NovosPorOrigem.RegeneradosDoBanco > 0);
    }

    [Fact]
    public void V2_VendaNovaGeraPontosNovosSoDoClienteQueComprou()
    {
        var r = V2(ComVendaNova());
        var n = r.Manifesto.NovosPorOrigem.RegeneradosDoBanco;

        Assert.True(n > 0);
        var novos = Linhas(r.TreinoTexto).Skip(_v1.TotalTreino).Take(n).Select(ClienteDaLinha).Distinct().ToList();
        Assert.Equal(new[] { "S003" }, novos);
    }

    [Fact]
    public void V2_NenhumExemploNovoEhDosClientesDaApresentacao()
    {
        var r = V2(ComVendaNova(), feedback: new[] { Feedback(1) });

        var novos = Linhas(r.TreinoTexto).Skip(_v1.TotalTreino).Select(ClienteDaLinha).ToList();
        Assert.DoesNotContain(novos, c => ChatbotSeedDados.ClientesDaApresentacao.Contains(c));
    }

    // ---------- Feedback revisado ----------

    [Fact]
    public void Feedback_SoEntraOAprovadoComRevisor()
    {
        var feedback = new[]
        {
            Feedback(1),
            Feedback(2, aprovado: false),
            Feedback(3, aprovado: null),           // linha sem decisão
            Feedback(4, revisor: " ")              // aprovado sem revisor: não conta como aprovado
        };

        var f = V2(feedback: feedback).Manifesto.Feedback;

        Assert.Equal(4, f.Revisados);
        Assert.Equal(1, f.Aprovados);
        Assert.Equal(3, f.NaoAprovados);
        Assert.Equal(1, f.AprovadosSemRevisor);
        Assert.Equal(new[] { 1 }, f.Incluidos);
    }

    [Fact]
    public void Feedback_AprovadoComDadoPessoalEhExcluidoDeNovo()
    {
        var feedback = new[]
        {
            Feedback(1, ajustar: p => $"{p} meu e-mail é ana@exemplo.com"),          // cru (escapou da máscara)
            Feedback(2, ajustar: p => $"{p} fone {MascaradorDados.Marcacao}")         // marca da máscara
        };

        var f = V2(feedback: feedback).Manifesto.Feedback;

        Assert.Empty(f.Incluidos);
        Assert.Equal(2, f.ExclusoesSegundaCamada[DatasetV2.ExclusaoDadoPessoal]);
    }

    [Fact]
    public void Feedback_DosClientesDaApresentacaoNaoEntraPorNenhumCaminho()
    {
        var feedback = new[]
        {
            Feedback(1, cliente: "S001"),                                                          // prompt e pseudônimo de S001
            Feedback(2, cliente: "S004", pseudonimo: DatasetExportador.Pseudonimo(CenarioDataset.Segredo, "S002")) // só o pseudônimo
        };

        var f = V2(feedback: feedback).Manifesto.Feedback;

        Assert.Empty(f.Incluidos);
        Assert.Equal(2, f.ExclusoesSegundaCamada[DatasetV2.ExclusaoApresentacao]);
    }

    [Fact]
    public void Feedback_EstruturaInvalidaEDuplicataSaoExcluidas()
    {
        var valido = Feedback(1);
        var semAssistente = valido with { FeedbackId = 2, Mensagens = valido.Mensagens!.Take(2).ToList() };
        var assistenteSemJson = valido with { FeedbackId = 3, Mensagens = valido.Mensagens!.Take(2).Append(new MensagemPrompt("assistant", "texto livre")).ToList() };
        var repetido = valido with { FeedbackId = 4 };

        var f = V2(feedback: new[] { valido, semAssistente, assistenteSemJson, repetido }).Manifesto.Feedback;

        Assert.Equal(new[] { 1 }, f.Incluidos);
        Assert.Equal(2, f.ExclusoesSegundaCamada[DatasetV2.ExclusaoEstrutura]);
        Assert.Equal(1, f.ExclusoesSegundaCamada[DatasetV2.ExclusaoDuplicata]);
    }

    [Fact]
    public void Feedback_LinhaDoArquivoDeRevisaoEhLidaComoOExportadorGrava()
    {
        var linha = "{\"feedbackId\":7,\"mensagemId\":9,\"clientePseudonimo\":\"abc\",\"versaoModelo\":\"sem-modelo\",\"tipo\":\"fora_do_tema\"," +
                    "\"pergunta\":\"oi\",\"resposta\":\"Eu ajudo com livros.\",\"messages\":[{\"role\":\"system\",\"content\":\"s\"}," +
                    "{\"role\":\"user\",\"content\":\"u\"},{\"role\":\"assistant\",\"content\":\"{}\"}],\"aprovado\":true,\"revisor\":\"Matheus\",\"observacao\":\"\"}";

        var f = DatasetV2.LerLinhaFeedback(linha);

        Assert.Equal(7, f.FeedbackId);
        Assert.True(f.Aprovado);
        Assert.Equal("Matheus", f.Revisor);
        Assert.Equal(new[] { "system", "user", "assistant" }, f.Mensagens!.Select(m => m.Role));
    }

    // ---------- Manifesto e pastas ----------

    [Fact]
    public async Task Manifesto_NaoTemCodigoDeClienteNemTextoDePergunta()
    {
        var feedback = Feedback(1);
        var pasta = Pasta("v2");
        await DatasetV2.GravarAsync(pasta, _v1, V2(ComVendaNova(), feedback: new[] { feedback }));

        var texto = File.ReadAllText(Path.Combine(pasta, DatasetExportador.ArquivoManifesto));

        Assert.DoesNotContain("\"S0", texto);
        Assert.DoesNotContain("@", texto);
        Assert.DoesNotContain(feedback.Pergunta!, texto);
        Assert.Contains("\"Versao\": \"v2\"", texto);
    }

    [Fact]
    public async Task Pasta_ExistenteComConteudoEhRecusadaNoV1ENoV2()
    {
        var ocupada = Pasta("ocupada");
        Directory.CreateDirectory(ocupada);
        File.WriteAllText(Path.Combine(ocupada, "qualquer.txt"), "x");
        var opcoes = CenarioDataset.Opcoes();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            DatasetV2.GravarAsync(ocupada, _v1, V2()));
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            DatasetExportador.ExportarAsync(GeradorDataset.Gerar(_catalogo, _clientes, _vendidos, opcoes), _clientes, ocupada, opcoes, "s", GeradoV1));
        Assert.Equal(new[] { "qualquer.txt" }, Directory.GetFiles(ocupada).Select(Path.GetFileName));
    }

    [Fact]
    public async Task Pasta_IgualAAnteriorEhRecusadaENadaMuda()
    {
        var hashAntes = DatasetExportador.HashSha256(File.ReadAllText(Path.Combine(_v1.Pasta, DatasetExportador.ArquivoTreino)));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => DatasetV2.GravarAsync(_v1.Pasta + Path.DirectorySeparatorChar, _v1, V2()));

        Assert.Contains("mesma do dataset anterior", ex.Message);
        Assert.Equal(hashAntes, DatasetExportador.HashSha256(File.ReadAllText(Path.Combine(_v1.Pasta, DatasetExportador.ArquivoTreino))));
    }
}
