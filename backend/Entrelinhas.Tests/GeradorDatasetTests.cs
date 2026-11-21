using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Entrelinhas.Api.Models;
using Entrelinhas.Api.Services.Chatbot;
using Xunit;

namespace Entrelinhas.Tests;

public class GeradorDatasetTests
{
    private static (List<LivroResumo> Catalogo, List<ClienteTreino> Clientes, Dictionary<int, int> Vendidos) Cenario()
    {
        var catalogo = ChatbotSeedDados.Livros
            .Select((s, i) => new LivroResumo(i + 1, s.Titulo, s.Autor, s.Categoria, s.Paginas, s.Sinopse, s.Ativo && s.Estoque > 0))
            .ToList();
        var porTitulo = catalogo.ToDictionary(l => l.Titulo);

        var clientes = ChatbotSeedDados.Clientes.Select(c => new ClienteTreino(
            c.Codigo,
            c.Categorias.Select(x => new PreferenciaCliente { Tipo = TipoPreferencia.Categoria, Valor = x, Origem = OrigemPreferencia.Perfil })
                .Concat(c.Autores.Select(x => new PreferenciaCliente { Tipo = TipoPreferencia.Autor, Valor = x, Origem = OrigemPreferencia.Perfil }))
                .ToList(),
            c.Compras.Select(x => new CompraHistorico(
                porTitulo[x.Titulo],
                DateTime.SpecifyKind(DateTime.ParseExact(x.Data, "yyyy-MM-dd", null).AddHours(15), DateTimeKind.Utc))).ToList()
        )).ToList();

        var vendidos = clientes.SelectMany(c => c.Compras).GroupBy(c => c.Livro.Id).ToDictionary(g => g.Key, g => g.Count());
        return (catalogo, clientes, vendidos);
    }

    private static OpcoesDataset Opcoes(int semente = 42, int repeticoes = 2) => new()
    {
        Semente = semente,
        Repeticoes = repeticoes,
        ClientesForaDoTreino = ChatbotSeedDados.ClientesDaApresentacao.ToHashSet()
    };

    private static ResultadoDataset Gerar(int semente = 42, int repeticoes = 2)
    {
        var (catalogo, clientes, vendidos) = Cenario();
        return GeradorDataset.Gerar(catalogo, clientes, vendidos, Opcoes(semente, repeticoes));
    }

    [Fact]
    public void Gera_OsSeisTiposDeResposta()
    {
        var r = Gerar();

        var tipos = r.Treino.Select(e => e.Tipo).Distinct().OrderBy(t => t).ToList();
        Assert.Equal(new[] { "duvida", "fora_do_tema", "livro_inexistente", "premissa_inviavel", "recomendacao", "sem_resultados" }, tipos);
    }

    [Fact]
    public void TodoExemploPassaNasRegrasDeValidacao()
    {
        var (catalogo, _, _) = Cenario();
        var r = Gerar();

        Assert.NotEmpty(r.Treino);
        foreach (var e in r.Treino.Concat(r.Avaliacao))
        {
            var validacao = RespostaValidator.Validar(e.Mensagens[2].Content, e.Contexto, catalogo);
            Assert.True(validacao.Valido, $"{e.Tipo} | {e.Contexto.Pergunta} | {validacao.Motivo}");
        }
    }

    [Fact]
    public void OsModelosDeFraseQuaseNuncaSaoReprovadosPeloValidador()
    {
        var r = Gerar();

        var total = r.Treino.Count + r.Avaliacao.Count + r.Descartados.Values.Sum();
        var taxa = r.Descartados.Values.Sum() / (double)total;
        Assert.True(taxa < 0.05, $"{taxa:P1} descartados. Amostras: {string.Join(" || ", r.AmostrasDeDescarte)}");
    }

    [Fact]
    public void ClientesDaApresentacaoFicamForaDoTreinoENaAvaliacao()
    {
        var r = Gerar();

        Assert.DoesNotContain(r.Treino, e => ChatbotSeedDados.ClientesDaApresentacao.Contains(e.ClienteCodigo));
        Assert.NotEmpty(r.Avaliacao);
        Assert.All(r.Avaliacao, e => Assert.Contains(e.ClienteCodigo, ChatbotSeedDados.ClientesDaApresentacao));
    }

    [Fact]
    public void AEntradaDoTreinoEIdenticaAEntradaDaInferencia()
    {
        var r = Gerar();

        foreach (var e in r.Treino.Take(200))
        {
            var inferencia = PromptBuilder.Montar(e.Contexto);
            Assert.Equal(inferencia[0], e.Mensagens[0]);
            Assert.Equal(inferencia[1], e.Mensagens[1]);
            Assert.Equal("assistant", e.Mensagens[2].Role);
        }
    }

    [Fact]
    public void MesmaSementeGeraOMesmoDatasetEOutraSementeGeraOutro()
    {
        string Assinatura(ResultadoDataset r) => string.Join("\n", r.Treino.Select(e => e.Mensagens[1].Content + e.Mensagens[2].Content));

        Assert.Equal(Assinatura(Gerar(42)), Assinatura(Gerar(42)));
        Assert.NotEqual(Assinatura(Gerar(42)), Assinatura(Gerar(7)));
    }

    [Fact]
    public void ComposicaoDosTiposFicaPerto_DoContrato()
    {
        var r = Gerar();
        double Parte(params string[] tipos) => r.Treino.Count(e => tipos.Contains(e.Tipo)) / (double)r.Treino.Count;

        Assert.InRange(Parte("recomendacao"), 0.30, 0.65);
        Assert.InRange(Parte("premissa_inviavel", "fora_do_tema"), 0.12, 0.40);
        Assert.InRange(Parte("duvida"), 0.06, 0.30);
        Assert.True(Parte("livro_inexistente") > 0.03);
        Assert.True(Parte("sem_resultados") > 0.03);
    }

    [Fact]
    public void NaoHaExemplosDuplicados()
    {
        var r = Gerar();

        var chaves = r.Treino.Select(e => e.Mensagens[1].Content + "###" + e.Mensagens[2].Content).ToList();
        Assert.Equal(chaves.Count, chaves.Distinct().Count());
    }

    [Fact]
    public void TiposSemLivrosNuncaTemLivros()
    {
        var r = Gerar();

        foreach (var e in r.Treino.Where(e => e.Tipo is "premissa_inviavel" or "fora_do_tema" or "sem_resultados"))
        {
            using var doc = JsonDocument.Parse(e.Mensagens[2].Content);
            Assert.Equal(0, doc.RootElement.GetProperty("livros").GetArrayLength());
        }
    }

    [Fact]
    public void ClienteNovoSemComprasTambemGeraExemplos()
    {
        var r = Gerar();

        Assert.Contains(r.Treino, e => e.ClienteCodigo == "S010" && e.PontoDaLinhaDoTempo == 0 && e.Tipo == "recomendacao");
        Assert.Contains(r.Treino, e => e.ClienteCodigo == "S010" && e.Tipo == "duvida");
    }

    [Fact]
    public void ODatasetCobreVariosPontosDaLinhaDoTempo()
    {
        var r = Gerar();

        var pontos = r.Treino.Where(e => e.ClienteCodigo == "S003").Select(e => e.PontoDaLinhaDoTempo).Distinct().OrderBy(p => p).ToList();
        Assert.Equal(new[] { 0, 1, 2, 3, 4, 5 }, pontos);
    }

    [Fact]
    public void OsTitulosInexistentesDoBancoDePerguntasNaoExistemNoCatalogo()
    {
        var (catalogo, _, _) = Cenario();

        foreach (var titulo in GeradorDataset.TitulosInexistentes)
            Assert.Empty(SelecaoLivros.BuscarCitados(catalogo, $"Vocês têm {titulo}?"));
    }

    [Fact]
    public void RecomendacoesCurtasRespeitamOLimiteDePaginas()
    {
        var (catalogo, _, _) = Cenario();
        var r = Gerar();

        var curtas = r.Treino.Where(e => e.Tipo == "recomendacao" && e.Mensagens[2].Content.Contains("\"max_paginas\":300")).ToList();
        Assert.NotEmpty(curtas);
        foreach (var e in curtas)
        {
            using var doc = JsonDocument.Parse(e.Mensagens[2].Content);
            foreach (var id in doc.RootElement.GetProperty("livros").EnumerateArray().Select(x => x.GetInt32()))
                Assert.True(catalogo.First(l => l.Id == id).NumeroPaginas <= GeradorDataset.LimiteCurto);
        }
    }

    [Fact]
    public async Task Exportador_GravaJsonlComTresMensagensEManifestoSemDadosPessoais()
    {
        var (_, clientes, _) = Cenario();
        var r = Gerar();
        var pasta = Path.Combine(Path.GetTempPath(), "entrelinhas-dataset-teste-" + Guid.NewGuid());

        try
        {
            var manifesto = await DatasetExportador.ExportarAsync(r, clientes, pasta, Opcoes(), "segredo-de-teste", new DateTime(2026, 11, 21, 12, 0, 0, DateTimeKind.Utc));

            var linhas = await File.ReadAllLinesAsync(Path.Combine(pasta, DatasetExportador.ArquivoTreino));
            Assert.Equal(r.Treino.Count, linhas.Length);
            using (var doc = JsonDocument.Parse(linhas[0]))
            {
                var roles = doc.RootElement.GetProperty("messages").EnumerateArray().Select(m => m.GetProperty("role").GetString()).ToList();
                Assert.Equal(new[] { "system", "user", "assistant" }, roles);
            }

            var bytes = await File.ReadAllBytesAsync(Path.Combine(pasta, DatasetExportador.ArquivoTreino));
            Assert.Equal(Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant(), manifesto.HashTreino);
            Assert.Equal(PromptBuilder.VersaoContrato, manifesto.VersaoContrato);
            Assert.Equal(clientes.Sum(c => c.Compras.Count), manifesto.ComprasConsideradas);

            var textoManifesto = await File.ReadAllTextAsync(Path.Combine(pasta, DatasetExportador.ArquivoManifesto));
            Assert.DoesNotContain("S001", textoManifesto);
            Assert.DoesNotContain("S002", textoManifesto);
            Assert.DoesNotContain("S010", textoManifesto);
            Assert.All(manifesto.PorCliente.Keys, k => Assert.Equal(12, k.Length));
        }
        finally
        {
            if (Directory.Exists(pasta)) Directory.Delete(pasta, recursive: true);
        }
    }

    [Fact]
    public void Pseudonimo_EstavelParaOMesmoSegredoEDiferenteParaOutro()
    {
        var a = DatasetExportador.Pseudonimo("segredo", "S001");

        Assert.Equal(a, DatasetExportador.Pseudonimo("segredo", "S001"));
        Assert.NotEqual(a, DatasetExportador.Pseudonimo("outro", "S001"));
        Assert.NotEqual(a, DatasetExportador.Pseudonimo("segredo", "S002"));
    }
}
