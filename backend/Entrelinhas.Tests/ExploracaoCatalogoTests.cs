using System.Text.Json;
using Entrelinhas.Api.Services.Chatbot;
using Xunit;

namespace Entrelinhas.Tests;

public class ExploracaoCatalogoTests
{
    private static readonly (List<LivroResumo> Catalogo, List<ClienteTreino> Clientes, Dictionary<int, int> Vendidos) Cenario = CenarioDataset.Criar();

    private static IReadOnlyList<ExemploTreino> Gerar() =>
        GeradorDataset.GerarExploracaoCatalogo(Cenario.Catalogo, Cenario.Clientes, Cenario.Vendidos, CenarioDataset.Opcoes());

    private static readonly string[] NovasReservadas =
    {
        "Quais são os títulos da loja?", "Quais livros você tem no catalogo?", "Quais obras compõem o acervo da livraria?",
        "Me passa uma ideia do que vocês vendem.", "Que tipo de livro dá pra encontrar aqui?"
    };

    // Todas as perguntas que algum banco pode gerar
    private static IEnumerable<string> PerguntasDeTodosOsBancos()
    {
        static IEnumerable<string> DoBanco(BancoPerguntas b) =>
            b.Genericas.Concat(b.PorCategoria).Concat(b.PorContexto.Select(x => x.Pergunta))
             .Concat(b.PorPaginasSemCategoria).Concat(b.PorPaginasComCategoria)
             .Concat(b.LivroCitadoPaginas).Concat(b.LivroCitadoAutor).Concat(b.LivroCitadoCategoria).Concat(b.LivroCitadoDisponivel)
             .Concat(b.HistoricoVazio).Concat(b.UltimoLivro).Concat(b.PaginasUltimoLivro).Concat(b.CategoriaUltimoLivro).Concat(b.LivrosComprados)
             .Concat(b.TituloInexistente).Concat(b.CategoriaInexistente).Concat(b.FormatosIndisponiveis.Select(x => x.Pergunta))
             .Concat(b.Inviaveis.Select(x => x.Pergunta)).Concat(b.ForaDoTema);

        return DoBanco(BancoPerguntas.Padrao)
            .Concat(DoBanco(FeedbackSeedDados.Variado))
            .Concat(BancoPerguntas.GenerosInexistentes.SelectMany(g => g.Perguntas))
            .Concat(BancoPerguntas.PedidosPorPaginas.Curto)
            .Concat(BancoPerguntas.PedidosPorPaginas.Operadores.SelectMany(o =>
                BancoPerguntas.PedidosPorPaginas.Modelos.Select(m => m.Replace("{frase}", o.Frase.Replace("{n}", "300")))))
            .Concat(BancoPerguntas.ExploracaoCatalogo);
    }

    // ---------- Banco ----------

    [Fact]
    public void Banco_TemAsDezFormulacoesESemFrasesDoPadrao()
    {
        Assert.Equal(10, BancoPerguntas.ExploracaoCatalogo.Distinct().Count());
        var p = BancoPerguntas.Padrao;
        var padrao = p.Genericas.Concat(p.PorCategoria).Concat(p.PorContexto.Select(x => x.Pergunta)).Concat(p.ForaDoTema).ToList();

        foreach (var q in BancoPerguntas.ExploracaoCatalogo)
            Assert.All(padrao, v1 => Assert.True(AvaliacaoManual.Jaccard(q, v1) < AvaliacaoManual.LimiteParecida, $"{q} ~ {v1}"));
    }

    [Fact]
    public void Reservadas_EstaoNaListaENenhumBancoAsGeraNemParecidas()
    {
        Assert.All(NovasReservadas, r => Assert.Contains(r, BancoPerguntas.PerguntasReservadasAvaliacao));

        foreach (var q in PerguntasDeTodosOsBancos())
        foreach (var r in BancoPerguntas.PerguntasReservadasAvaliacao)
            Assert.True(AvaliacaoManual.Jaccard(q, r) < AvaliacaoManual.LimiteParecida, $"o banco gera \"{q}\", parecida com a reservada \"{r}\"");
    }

    [Fact]
    public void Banco_NaoCitaLivrosDoCatalogo()
    {
        Assert.All(BancoPerguntas.ExploracaoCatalogo, q => Assert.Empty(SelecaoLivros.BuscarCitados(Cenario.Catalogo, q)));
    }

    // ---------- Exemplos ----------

    [Fact]
    public void Gerar_TresPorClienteDeTreinoEmRodizio()
    {
        var exemplos = Gerar();

        Assert.Equal(24, exemplos.Count); // 8 clientes de treino x 3
        Assert.DoesNotContain(exemplos, e => ChatbotSeedDados.ClientesDaApresentacao.Contains(e.ClienteCodigo));
        Assert.All(exemplos.GroupBy(e => e.ClienteCodigo), g => Assert.Equal(GeradorDataset.ExploracaoPorCliente, g.Count()));
        Assert.Equal(BancoPerguntas.ExploracaoCatalogo.OrderBy(x => x), exemplos.Select(e => e.Contexto.Pergunta).Distinct().OrderBy(x => x));
        Assert.Equal(exemplos.Count, exemplos.Select(e => DatasetExportador.LinhaTreino(e.Mensagens)).Distinct().Count());
    }

    [Fact]
    public void Gerar_RecomendacaoComTresLivrosValidaESemAfirmacoesForaDosDados()
    {
        var categorias = Cenario.Catalogo.Select(l => TextoNormalizador.Normalizar(l.Categoria)).Distinct().ToList();

        foreach (var e in Gerar())
        {
            var json = e.Mensagens[2].Content;
            Assert.True(RespostaValidator.Validar(json, e.Contexto, Cenario.Catalogo).Valido, json);

            using var doc = JsonDocument.Parse(json);
            var r = doc.RootElement;
            Assert.Equal("recomendacao", r.GetProperty("tipo").GetString());
            var livros = r.GetProperty("livros").EnumerateArray().Select(x => x.GetInt32()).ToList();
            Assert.Equal(3, livros.Count);
            Assert.All(livros, id => Assert.Contains(e.Contexto.Candidatos, c => c.Id == id));
            Assert.Empty(r.GetProperty("criterios").EnumerateObject());

            var texto = TextoNormalizador.Normalizar(r.GetProperty("resposta").GetString());
            Assert.DoesNotContain("mais vendid", texto);
            Assert.All(categorias, c => Assert.False(TextoNormalizador.ContemFrase(texto, c), $"cita a categoria {c}"));
            Assert.Contains("exploracao_catalogo", e.Regras);
        }
    }

    // ---------- Integração com o v2 ----------

    [Fact]
    public async Task V2_ExploracaoEntraComoOrigemPropriaEOHashDoV1NaoMuda()
    {
        var opcoes = CenarioDataset.Opcoes();
        var pastaV1 = CenarioDataset.PastaTemporaria("v1-exploracao");
        try
        {
            var v1 = await DatasetExportador.ExportarAsync(GeradorDataset.Gerar(Cenario.Catalogo, Cenario.Clientes, Cenario.Vendidos, opcoes),
                Cenario.Clientes, pastaV1, opcoes, CenarioDataset.Segredo, new DateTime(2026, 11, 21, 4, 0, 0, DateTimeKind.Utc));
            Assert.Equal("0e6514762135bb2f82fe01d01c64b3fe946f80caf93e1303a39b7affe907658c", v1.HashTreino);

            var anterior = DatasetV2.LerAnterior(pastaV1);
            var paginas = GeradorDataset.GerarPaginasDificeisComDescartes(Cenario.Catalogo, Cenario.Clientes, Cenario.Vendidos, opcoes);
            var exploracao = Gerar();

            var r = DatasetV2.Combinar(anterior, opcoes,
                GeradorDataset.Gerar(Cenario.Catalogo, Cenario.Clientes, Cenario.Vendidos, opcoes), Array.Empty<ExemploTreino>(),
                Array.Empty<FeedbackRevisado>(), CenarioDataset.Segredo, 34, 0, DateTime.UtcNow,
                paginas.Exemplos, null, paginas.SemResultadosFalso, exploracao);

            var m = r.Manifesto;
            Assert.Equal(exploracao.Count, m.NovosPorOrigem.ExploracaoCatalogo);
            Assert.Equal(m.ExemplosNovos, m.NovosPorOrigem.RegeneradosDoBanco + m.NovosPorOrigem.GenerosInexistentes
                + m.NovosPorOrigem.PaginasDificeis + m.NovosPorOrigem.ExploracaoCatalogo + m.NovosPorOrigem.Feedback);

            // Depois das páginas difíceis, antes do feedback
            var linhas = r.TreinoTexto.Split('\n').Where(l => l.Length > 0).ToList();
            var inicio = anterior.TotalTreino + m.NovosPorOrigem.RegeneradosDoBanco + m.NovosPorOrigem.GenerosInexistentes + m.NovosPorOrigem.PaginasDificeis;
            Assert.Equal(exploracao.Select(e => DatasetExportador.LinhaTreino(e.Mensagens)), linhas.Skip(inicio).Take(exploracao.Count));
            Assert.StartsWith(anterior.TreinoTexto, r.TreinoTexto, StringComparison.Ordinal);
        }
        finally
        {
            if (Directory.Exists(pastaV1)) Directory.Delete(pastaV1, recursive: true);
        }
    }
}
