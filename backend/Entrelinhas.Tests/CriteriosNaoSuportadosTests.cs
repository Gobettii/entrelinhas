using System.Text.Json;
using System.Text.RegularExpressions;
using Entrelinhas.Api.Models;
using Entrelinhas.Api.Services.Chatbot;
using Xunit;

namespace Entrelinhas.Tests;

public class CriteriosNaoSuportadosTests
{
    private static readonly (List<LivroResumo> Catalogo, List<ClienteTreino> Clientes, Dictionary<int, int> Vendidos) Cenario = CenarioDataset.Criar();

    private static IReadOnlyList<ExemploTreino> Gerar() =>
        GeradorDataset.GerarCriteriosNaoSuportados(Cenario.Catalogo, Cenario.Clientes, Cenario.Vendidos, CenarioDataset.Opcoes());

    private static readonly string[] NovasReservadas =
    {
        "Queria algo de policial com bastante reviravolta.", "Tem alguma coisa publicada nos anos 90?",
        "Me indica o livro mais barato que vocês têm.", "me recomende um livro de 2005",
        "me recomende outros agora", "Você me recomendou o mesmo livro duas vezes"
    };

    private static IEnumerable<string> Padrao()
    {
        var b = BancoPerguntas.Padrao;
        return b.Genericas.Concat(b.PorCategoria).Concat(b.PorContexto.Select(x => x.Pergunta))
            .Concat(b.PorPaginasSemCategoria).Concat(b.PorPaginasComCategoria)
            .Concat(b.LivroCitadoPaginas).Concat(b.LivroCitadoAutor).Concat(b.LivroCitadoCategoria).Concat(b.LivroCitadoDisponivel)
            .Concat(b.HistoricoVazio).Concat(b.UltimoLivro).Concat(b.PaginasUltimoLivro).Concat(b.CategoriaUltimoLivro).Concat(b.LivrosComprados)
            .Concat(b.TituloInexistente).Concat(b.CategoriaInexistente).Concat(b.FormatosIndisponiveis.Select(x => x.Pergunta))
            .Concat(b.Inviaveis.Select(x => x.Pergunta)).Concat(b.ForaDoTema);
    }

    // Todas as perguntas que algum banco pode gerar, inclusive o novo
    private static IEnumerable<string> TodosOsBancos()
    {
        var v = FeedbackSeedDados.Variado;
        var variado = v.Genericas.Concat(v.PorCategoria).Concat(v.PorContexto.Select(x => x.Pergunta))
            .Concat(v.PorPaginasSemCategoria).Concat(v.PorPaginasComCategoria)
            .Concat(v.LivroCitadoPaginas).Concat(v.LivroCitadoAutor).Concat(v.LivroCitadoCategoria).Concat(v.LivroCitadoDisponivel)
            .Concat(v.HistoricoVazio).Concat(v.UltimoLivro).Concat(v.PaginasUltimoLivro).Concat(v.CategoriaUltimoLivro).Concat(v.LivrosComprados)
            .Concat(v.TituloInexistente).Concat(v.CategoriaInexistente).Concat(v.FormatosIndisponiveis.Select(x => x.Pergunta))
            .Concat(v.Inviaveis.Select(x => x.Pergunta)).Concat(v.ForaDoTema);

        return Padrao().Concat(variado)
            .Concat(BancoPerguntas.GenerosInexistentes.SelectMany(g => g.Perguntas))
            .Concat(BancoPerguntas.PedidosPorPaginas.Curto)
            .Concat(BancoPerguntas.PedidosPorPaginas.Operadores.SelectMany(o =>
                BancoPerguntas.PedidosPorPaginas.Modelos.Select(m => m.Replace("{frase}", o.Frase.Replace("{n}", "300")))))
            .Concat(BancoPerguntas.ExploracaoCatalogo)
            .Concat(BancoPerguntas.CriteriosNaoSuportados);
    }

    // ---------- Banco ----------

    [Fact]
    public void Banco_TemAs14FormulacoesSemFrasesDoPadraoNemParecidas()
    {
        Assert.Equal(14, BancoPerguntas.CriteriosNaoSuportados.Distinct().Count());
        foreach (var q in BancoPerguntas.CriteriosNaoSuportados)
            Assert.All(Padrao(), p => Assert.True(AvaliacaoManual.Jaccard(q, p) < AvaliacaoManual.LimiteParecida, $"{q} ~ {p}"));
    }

    [Fact]
    public void Reservadas_EstaoNaListaENenhumBancoAsGeraNemParecidas()
    {
        Assert.All(NovasReservadas, r => Assert.Contains(r, BancoPerguntas.PerguntasReservadasAvaliacao));

        foreach (var q in TodosOsBancos())
        foreach (var r in BancoPerguntas.PerguntasReservadasAvaliacao)
            Assert.True(AvaliacaoManual.Jaccard(q, r) < AvaliacaoManual.LimiteParecida, $"o banco gera \"{q}\", parecida com a reservada \"{r}\"");
    }

    [Fact]
    public void Banco_NaoCitaLivrosDoCatalogo()
    {
        Assert.All(BancoPerguntas.CriteriosNaoSuportados, q => Assert.Empty(SelecaoLivros.BuscarCitados(Cenario.Catalogo, q)));
    }

    // ---------- Exemplos ----------

    [Fact]
    public void Gerar_TresPorClienteDeTreinoEmRodizioSemDuplicatas()
    {
        var exemplos = Gerar();

        Assert.Equal(24, exemplos.Count); // 8 clientes de treino x 3
        Assert.DoesNotContain(exemplos, e => ChatbotSeedDados.ClientesDaApresentacao.Contains(e.ClienteCodigo));
        Assert.All(exemplos.GroupBy(e => e.ClienteCodigo), g => Assert.Equal(GeradorDataset.CriteriosNaoSuportadosPorCliente, g.Count()));
        Assert.Equal(BancoPerguntas.CriteriosNaoSuportados.OrderBy(x => x), exemplos.Select(e => e.Contexto.Pergunta).Distinct().OrderBy(x => x));
        Assert.Equal(exemplos.Count, exemplos.Select(e => DatasetExportador.LinhaTreino(e.Mensagens)).Distinct().Count());
    }

    [Fact]
    public void Gerar_RecomendacaoValidaComCriteriosVaziosEUmATresLivros()
    {
        foreach (var e in Gerar())
        {
            var json = e.Mensagens[2].Content;
            Assert.True(RespostaValidator.Validar(json, e.Contexto, Cenario.Catalogo).Valido, json);

            using var doc = JsonDocument.Parse(json);
            var r = doc.RootElement;
            Assert.Equal("recomendacao", r.GetProperty("tipo").GetString());
            Assert.InRange(r.GetProperty("livros").GetArrayLength(), 1, 3);
            Assert.Empty(r.GetProperty("criterios").EnumerateObject());
            Assert.Contains("criterio_nao_suportado", e.Regras);
        }
    }

    [Fact]
    public void Gerar_TextoDizQueOFiltroNaoExisteENaoRepeteNumerosDaPergunta()
    {
        foreach (var e in Gerar())
        {
            using var doc = JsonDocument.Parse(e.Mensagens[2].Content);
            var resposta = doc.RootElement.GetProperty("resposta").GetString()!;
            var normalizada = TextoNormalizador.Normalizar(resposta);

            Assert.Matches("nao tenho esse filtro|nao consigo aplicar|nao consigo filtrar", normalizada);
            foreach (Match n in Regex.Matches(e.Contexto.Pergunta, @"\d+"))
                Assert.DoesNotContain(n.Value, Regex.Replace(resposta, @"\{\{livro:\d+\}\}", ""));
            // Não afirma que atende ao pedido
            Assert.DoesNotContain("atende", normalizada);
        }
    }

    [Fact]
    public void Gerar_GostoPorCategoriaSoQuandoEstaNasPreferencias()
    {
        foreach (var e in Gerar().Where(x => x.Mensagens[2].Content.Contains("gosto por")))
        {
            var cliente = Cenario.Clientes.Single(c => c.Codigo == e.ClienteCodigo);
            var preferidas = cliente.Preferencias.Where(p => p.Tipo == TipoPreferencia.Categoria).Select(p => p.Valor).ToList();
            Assert.Contains(preferidas, p => e.Mensagens[2].Content.Contains($"gosto por {p}"));
        }
    }

    // ---------- Integração com o v2 ----------

    [Fact]
    public async Task V2_CriteriosNaoSuportadosEntramDepoisDaExploracaoEOHashDoV1NaoMuda()
    {
        var opcoes = CenarioDataset.Opcoes();
        var pastaV1 = CenarioDataset.PastaTemporaria("v1-criterios");
        try
        {
            var v1 = await DatasetExportador.ExportarAsync(GeradorDataset.Gerar(Cenario.Catalogo, Cenario.Clientes, Cenario.Vendidos, opcoes),
                Cenario.Clientes, pastaV1, opcoes, CenarioDataset.Segredo, new DateTime(2026, 11, 21, 4, 0, 0, DateTimeKind.Utc));
            Assert.Equal("0e6514762135bb2f82fe01d01c64b3fe946f80caf93e1303a39b7affe907658c", v1.HashTreino);

            var anterior = DatasetV2.LerAnterior(pastaV1);
            var exploracao = GeradorDataset.GerarExploracaoCatalogo(Cenario.Catalogo, Cenario.Clientes, Cenario.Vendidos, opcoes);
            var criterios = Gerar();

            var r = DatasetV2.Combinar(anterior, opcoes,
                GeradorDataset.Gerar(Cenario.Catalogo, Cenario.Clientes, Cenario.Vendidos, opcoes), Array.Empty<ExemploTreino>(),
                Array.Empty<FeedbackRevisado>(), CenarioDataset.Segredo, 34, 0, DateTime.UtcNow,
                null, null, 0, exploracao, criterios);

            var m = r.Manifesto;
            Assert.Equal(criterios.Count, m.NovosPorOrigem.CriteriosNaoSuportados);
            Assert.Equal(m.ExemplosNovos, m.NovosPorOrigem.RegeneradosDoBanco + m.NovosPorOrigem.GenerosInexistentes
                + m.NovosPorOrigem.PaginasDificeis + m.NovosPorOrigem.ExploracaoCatalogo + m.NovosPorOrigem.CriteriosNaoSuportados
                + m.NovosPorOrigem.Feedback);

            var linhas = r.TreinoTexto.Split('\n').Where(l => l.Length > 0).ToList();
            var inicio = anterior.TotalTreino + m.NovosPorOrigem.RegeneradosDoBanco + m.NovosPorOrigem.GenerosInexistentes
                + m.NovosPorOrigem.PaginasDificeis + m.NovosPorOrigem.ExploracaoCatalogo;
            Assert.Equal(criterios.Select(e => DatasetExportador.LinhaTreino(e.Mensagens)), linhas.Skip(inicio).Take(criterios.Count));
            Assert.StartsWith(anterior.TreinoTexto, r.TreinoTexto, StringComparison.Ordinal);
        }
        finally
        {
            if (Directory.Exists(pastaV1)) Directory.Delete(pastaV1, recursive: true);
        }
    }
}
