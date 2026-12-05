using System.Text.Json;
using Entrelinhas.Api.Services.Chatbot;
using Xunit;

namespace Entrelinhas.Tests;

public class GenerosInexistentesTests
{
    private static IReadOnlyList<ExemploTreino> Gerar()
    {
        var (catalogo, clientes, vendidos) = CenarioDataset.Criar();
        return GeradorDataset.GerarGenerosInexistentes(catalogo, clientes, vendidos, CenarioDataset.Opcoes());
    }

    [Fact]
    public void Banco_TemDezGenerosComTresFormulacoesCada()
    {
        Assert.Equal(10, BancoPerguntas.GenerosInexistentes.Count);
        Assert.All(BancoPerguntas.GenerosInexistentes, g => Assert.Equal(3, g.Perguntas.Distinct().Count()));
    }

    [Fact]
    public void Banco_NaoUsaOsGenerosReservadosParaAAvaliacao()
    {
        var reservados = BancoPerguntas.GenerosReservadosAvaliacao.Select(TextoNormalizador.Normalizar).ToList();
        Assert.Equal(new[] { "aventura", "humor", "economia", "saude" }, reservados);

        foreach (var (genero, perguntas) in BancoPerguntas.GenerosInexistentes)
        {
            Assert.DoesNotContain(TextoNormalizador.Normalizar(genero), reservados);
            foreach (var pergunta in perguntas)
                Assert.All(reservados, r => Assert.False(TextoNormalizador.ContemFrase(TextoNormalizador.Normalizar(pergunta), r), $"{pergunta} usa '{r}'"));
        }
    }

    [Fact]
    public void Banco_NaoEstaNoPadraoDaV1()
    {
        var perguntasV1 = BancoPerguntas.Padrao.CategoriaInexistente.Concat(BancoPerguntas.Padrao.Genericas).ToHashSet();
        Assert.DoesNotContain(BancoPerguntas.GenerosInexistentes.SelectMany(g => g.Perguntas), perguntasV1.Contains);
    }

    [Fact]
    public void Banco_GenerosNaoExistemNoCatalogoENaoCitamLivros()
    {
        var (catalogo, _, _) = CenarioDataset.Criar();
        var categorias = catalogo.Select(l => TextoNormalizador.Normalizar(l.Categoria)).ToHashSet();

        foreach (var (genero, perguntas) in BancoPerguntas.GenerosInexistentes)
        {
            Assert.DoesNotContain(TextoNormalizador.Normalizar(genero), categorias);
            Assert.All(perguntas, p => Assert.Empty(SelecaoLivros.BuscarCitados(catalogo, p)));
        }
    }

    [Fact]
    public void Gerar_TrintaExemplosValidosNoFormatoDoV1()
    {
        var (catalogo, _, _) = CenarioDataset.Criar();
        var exemplos = Gerar();

        Assert.Equal(30, exemplos.Count);
        foreach (var e in exemplos)
        {
            Assert.Equal("sem_resultados", e.Tipo);
            var json = e.Mensagens[2].Content;
            Assert.True(RespostaValidator.Validar(json, e.Contexto, catalogo).Valido, json);

            using var doc = JsonDocument.Parse(json);
            Assert.Equal(0, doc.RootElement.GetProperty("livros").GetArrayLength());
            var categoria = doc.RootElement.GetProperty("criterios").GetProperty("categoria").GetString(); // R1: como o v1
            Assert.Contains(BancoPerguntas.GenerosInexistentes, g => g.Genero == categoria);
            Assert.Equal($"Não encontrei livros de {categoria} no catálogo. Posso sugerir uma leitura de outra categoria, se você quiser.",
                doc.RootElement.GetProperty("resposta").GetString());
        }
    }

    [Fact]
    public void Gerar_EmRodizioEntreOsClientesDeTreinoNoUltimoPonto()
    {
        var (_, clientes, _) = CenarioDataset.Criar();
        var exemplos = Gerar();

        Assert.DoesNotContain(exemplos, e => ChatbotSeedDados.ClientesDaApresentacao.Contains(e.ClienteCodigo));
        var deTreino = clientes.Where(c => !ChatbotSeedDados.ClientesDaApresentacao.Contains(c.Codigo)).ToList();
        Assert.Equal(deTreino.Select(c => c.Codigo).OrderBy(c => c), exemplos.Select(e => e.ClienteCodigo).Distinct().OrderBy(c => c));
        Assert.All(exemplos, e => Assert.Equal(deTreino.Single(c => c.Codigo == e.ClienteCodigo).Compras.Count, e.PontoDaLinhaDoTempo));
    }
}
