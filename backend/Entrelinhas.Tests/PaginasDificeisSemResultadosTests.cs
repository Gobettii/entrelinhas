using System.Text.Json;
using Entrelinhas.Api.Services.Chatbot;
using Xunit;

namespace Entrelinhas.Tests;

// Opção 1: os exemplos difíceis nunca dizem "nenhum título atende" quando o catálogo ativo tem livro que atende
public class PaginasDificeisSemResultadosTests
{
    private static readonly (List<LivroResumo> Catalogo, List<ClienteTreino> Clientes, Dictionary<int, int> Vendidos) Cenario = CenarioDataset.Criar();

    private static ResultadoPaginasDificeis Gerar() =>
        GeradorDataset.GerarPaginasDificeisComDescartes(Cenario.Catalogo, Cenario.Clientes, Cenario.Vendidos, CenarioDataset.Opcoes());

    [Fact]
    public void NenhumSemResultadosDizQueNadaAtendeHavendoLivroQueAtende()
    {
        foreach (var e in Gerar().Exemplos.Where(e => e.Tipo == "sem_resultados"))
        {
            using var doc = JsonDocument.Parse(e.Mensagens[2].Content);
            var criterios = doc.RootElement.GetProperty("criterios");
            var maximo = criterios.TryGetProperty("max_paginas", out var mx);
            var limite = maximo ? mx.GetInt32() : criterios.GetProperty("min_paginas").GetInt32();

            Assert.DoesNotContain(Cenario.Catalogo, l => l.Disponivel && (maximo ? l.NumeroPaginas <= limite : l.NumeroPaginas >= limite));
        }
    }

    [Fact]
    public void OsCasosFalsosSaoDescartadosEContados()
    {
        var r = Gerar();

        // S004 (máx. 150: há O Pequeno Príncipe e A Metamorfose, 96 págs) e S006 (mín. 700: há It - A Coisa, 1104 págs)
        Assert.True(r.SemResultadosFalso >= 5, $"descartados: {r.SemResultadosFalso}");
        Assert.DoesNotContain(r.Exemplos, e => e.Contexto.Pergunta.Contains("150 páginas") || e.Contexto.Pergunta.Contains("700 páginas"));
        Assert.Equal(r.Exemplos.Select(e => DatasetExportador.LinhaTreino(e.Mensagens)),
            GeradorDataset.GerarPaginasDificeis(Cenario.Catalogo, Cenario.Clientes, Cenario.Vendidos, CenarioDataset.Opcoes())
                .Select(e => DatasetExportador.LinhaTreino(e.Mensagens)));
    }

    [Fact]
    public async Task ManifestoV2RegistraOsDescartadosEOHashDoV1NaoMuda()
    {
        var opcoes = CenarioDataset.Opcoes();
        var pastaV1 = CenarioDataset.PastaTemporaria("v1-sem-resultados");
        try
        {
            var v1 = await DatasetExportador.ExportarAsync(GeradorDataset.Gerar(Cenario.Catalogo, Cenario.Clientes, Cenario.Vendidos, opcoes),
                Cenario.Clientes, pastaV1, opcoes, CenarioDataset.Segredo, new DateTime(2026, 11, 21, 4, 0, 0, DateTimeKind.Utc));
            Assert.Equal("0e6514762135bb2f82fe01d01c64b3fe946f80caf93e1303a39b7affe907658c", v1.HashTreino);

            var paginas = Gerar();
            var r = DatasetV2.Combinar(DatasetV2.LerAnterior(pastaV1), opcoes,
                GeradorDataset.Gerar(Cenario.Catalogo, Cenario.Clientes, Cenario.Vendidos, opcoes), Array.Empty<ExemploTreino>(),
                Array.Empty<FeedbackRevisado>(), CenarioDataset.Segredo, 34, 0, DateTime.UtcNow, paginas.Exemplos, null, paginas.SemResultadosFalso);

            Assert.Equal(new DescartadosPaginasDificeis(paginas.SemResultadosFalso), r.Manifesto.DescartadosPaginasDificeis);
            Assert.Equal(paginas.Exemplos.Count, r.Manifesto.NovosPorOrigem.PaginasDificeis);
        }
        finally
        {
            if (Directory.Exists(pastaV1)) Directory.Delete(pastaV1, recursive: true);
        }
    }
}
