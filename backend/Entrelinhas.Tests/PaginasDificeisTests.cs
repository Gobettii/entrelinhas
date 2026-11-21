using System.Text.Json;
using Entrelinhas.Api.Services.Chatbot;
using Xunit;

namespace Entrelinhas.Tests;

public class PaginasDificeisTests
{
    private static readonly (List<LivroResumo> Catalogo, List<ClienteTreino> Clientes, Dictionary<int, int> Vendidos) Cenario = CenarioDataset.Criar();

    private static IReadOnlyList<ExemploTreino> Gerar() =>
        GeradorDataset.GerarPaginasDificeis(Cenario.Catalogo, Cenario.Clientes, Cenario.Vendidos, CenarioDataset.Opcoes());

    private static IEnumerable<string> PerguntasDoBanco() =>
        BancoPerguntas.PedidosPorPaginas.Curto.Concat(
            BancoPerguntas.PedidosPorPaginas.Operadores.SelectMany(o =>
                BancoPerguntas.PedidosPorPaginas.Modelos.Select(m => m.Replace("{frase}", o.Frase.Replace("{n}", "300")))));

    // ---------- Banco ----------

    [Fact]
    public void Banco_NaoRepeteNenhumaPerguntaDoPadraoDaV1()
    {
        var p = BancoPerguntas.Padrao;
        var v1 = p.Genericas.Concat(p.PorCategoria).Concat(p.PorContexto.Select(x => x.Pergunta))
            .Concat(p.PorPaginasSemCategoria).Concat(p.PorPaginasComCategoria)
            .Select(TextoNormalizador.Normalizar).ToHashSet();

        Assert.DoesNotContain(PerguntasDoBanco(), q => v1.Contains(TextoNormalizador.Normalizar(q)));
    }

    [Fact]
    public void Banco_CurtoSoComSinonimosDiretosSemRapidoNemEmUmDia()
    {
        foreach (var q in BancoPerguntas.PedidosPorPaginas.Curto.Select(TextoNormalizador.Normalizar))
        {
            Assert.Matches(@"\b(curto|curta|curtinho|pequeno|poucas paginas)\b", q);
            Assert.DoesNotContain("rapido", q);
            Assert.DoesNotContain("em um dia", q);
        }
    }

    [Fact]
    public void Banco_NaoTemGenerosReservadosNemAsPerguntasDaAvaliacao()
    {
        var reservadasAvaliacao = BancoPerguntas.PerguntasReservadasAvaliacao.Select(TextoNormalizador.Normalizar).ToHashSet();
        var generos = BancoPerguntas.GenerosReservadosAvaliacao.Select(TextoNormalizador.Normalizar).ToList();

        foreach (var q in PerguntasDoBanco().Select(TextoNormalizador.Normalizar))
        {
            Assert.DoesNotContain(q, reservadasAvaliacao);
            Assert.All(generos, g => Assert.False(TextoNormalizador.ContemFrase(q, g)));
        }
    }

    // ---------- Exemplos difíceis ----------

    [Fact]
    public void Gerar_CercaDeQuatroPorClienteDeTreino()
    {
        var exemplos = Gerar();

        Assert.DoesNotContain(exemplos, e => ChatbotSeedDados.ClientesDaApresentacao.Contains(e.ClienteCodigo));
        Assert.All(exemplos.GroupBy(e => e.ClienteCodigo), g => Assert.InRange(g.Count(), 1, GeradorDataset.DificeisPorCliente));
        Assert.InRange(exemplos.Count, 24, 32);
        Assert.Equal(exemplos.Count, exemplos.Select(e => DatasetExportador.LinhaTreino(e.Mensagens)).Distinct().Count());
    }

    [Fact]
    public void Gerar_TodoExemploEhDificilEAResostaCumpreOLimite()
    {
        var porId = Cenario.Catalogo.ToDictionary(l => l.Id);

        foreach (var e in Gerar())
        {
            var json = e.Mensagens[2].Content;
            Assert.True(RespostaValidator.Validar(json, e.Contexto, Cenario.Catalogo).Valido, json);

            using var doc = JsonDocument.Parse(json);
            var criterios = doc.RootElement.GetProperty("criterios");
            var maximo = criterios.TryGetProperty("max_paginas", out var mx);
            var limite = maximo ? mx.GetInt32() : criterios.GetProperty("min_paginas").GetInt32();

            // O 1º candidato da categoria preferida (como o modelo vê) passa do limite por até 15%
            var cliente = Cenario.Clientes.Single(c => c.Codigo == e.ClienteCodigo);
            var preferidas = cliente.Preferencias.Where(p => p.Tipo == Entrelinhas.Api.Models.TipoPreferencia.Categoria)
                .Select(p => TextoNormalizador.Normalizar(p.Valor)).ToHashSet();
            var preferido = e.Contexto.Candidatos.First(l => preferidas.Contains(TextoNormalizador.Normalizar(l.Categoria)));
            Assert.True(maximo ? preferido.NumeroPaginas > limite : preferido.NumeroPaginas < limite, $"{e.Contexto.Pergunta}: {preferido.Titulo}");
            Assert.InRange(Math.Abs(preferido.NumeroPaginas - limite) / (double)limite, 0, GeradorDataset.MargemDificil);

            // A resposta nunca indica o preferido que passa do limite; o indicado cumpre o limite
            var livros = doc.RootElement.GetProperty("livros").EnumerateArray().Select(x => x.GetInt32()).ToList();
            Assert.DoesNotContain(preferido.Id, livros);
            Assert.All(livros, id => Assert.True(maximo ? porId[id].NumeroPaginas <= limite : porId[id].NumeroPaginas >= limite));
            Assert.Contains("paginas_dificil", e.Regras);
        }
    }

    [Fact]
    public void Gerar_CurtoUsaMaximoDe300ESoAsFormulacoesNovas()
    {
        var curtos = Gerar().Where(e => BancoPerguntas.PedidosPorPaginas.Curto.Contains(e.Contexto.Pergunta)).ToList();

        Assert.NotEmpty(curtos); // O Hobbit (310) é o 1º preferido de quem gosta de Fantasia: o caso do teste ao vivo
        Assert.All(curtos, e => Assert.Contains("\"max_paginas\":300", e.Mensagens[2].Content));
    }

    [Fact]
    public void Gerar_InclusiveQuandoNadaDaCategoriaPreferidaCabe()
    {
        // Ao menos um exemplo indica um livro de categoria que o cliente não marcou como preferida
        var foraDaPreferencia = Gerar().Count(e =>
        {
            var cliente = Cenario.Clientes.Single(c => c.Codigo == e.ClienteCodigo);
            using var doc = JsonDocument.Parse(e.Mensagens[2].Content);
            var livros = doc.RootElement.GetProperty("livros").EnumerateArray().Select(x => x.GetInt32()).ToList();
            return livros.Any(id => !cliente.Preferencias.Any(p => TextoNormalizador.Normalizar(p.Valor) ==
                TextoNormalizador.Normalizar(Cenario.Catalogo.Single(l => l.Id == id).Categoria)));
        });

        Assert.True(foraDaPreferencia > 0);
    }

    [Fact]
    public void Gerar_EhDeterministico()
    {
        Assert.Equal(Gerar().Select(e => DatasetExportador.LinhaTreino(e.Mensagens)), Gerar().Select(e => DatasetExportador.LinhaTreino(e.Mensagens)));
    }

    // ---------- Integração com o v2 ----------

    [Fact]
    public async Task V2_PaginasDificeisEntramComoOrigemPropriaDepoisDosGeneros()
    {
        var pastaV1 = CenarioDataset.PastaTemporaria("v1-paginas");
        try
        {
            var opcoes = CenarioDataset.Opcoes();
            await DatasetExportador.ExportarAsync(GeradorDataset.Gerar(Cenario.Catalogo, Cenario.Clientes, Cenario.Vendidos, opcoes),
                Cenario.Clientes, pastaV1, opcoes, CenarioDataset.Segredo, new DateTime(2026, 11, 21, 4, 0, 0, DateTimeKind.Utc));
            var anterior = DatasetV2.LerAnterior(pastaV1);
            var generos = GeradorDataset.GerarGenerosInexistentes(Cenario.Catalogo, Cenario.Clientes, Cenario.Vendidos, opcoes);
            var paginas = Gerar();

            var r = DatasetV2.Combinar(anterior, opcoes,
                GeradorDataset.Gerar(Cenario.Catalogo, Cenario.Clientes, Cenario.Vendidos, opcoes), generos,
                Array.Empty<FeedbackRevisado>(), CenarioDataset.Segredo, 34, 0, DateTime.UtcNow, paginas);

            var m = r.Manifesto;
            Assert.Equal(paginas.Count, m.NovosPorOrigem.PaginasDificeis);
            Assert.Equal(m.ExemplosNovos, m.NovosPorOrigem.RegeneradosDoBanco + m.NovosPorOrigem.GenerosInexistentes
                + m.NovosPorOrigem.PaginasDificeis + m.NovosPorOrigem.Feedback);
            var linhas = r.TreinoTexto.Split('\n').Where(l => l.Length > 0).ToList();
            var inicioPaginas = anterior.TotalTreino + m.NovosPorOrigem.RegeneradosDoBanco + m.NovosPorOrigem.GenerosInexistentes;
            Assert.Equal(paginas.Select(e => DatasetExportador.LinhaTreino(e.Mensagens)), linhas.Skip(inicioPaginas).Take(paginas.Count));
            Assert.StartsWith(anterior.TreinoTexto, r.TreinoTexto, StringComparison.Ordinal);
        }
        finally
        {
            if (Directory.Exists(pastaV1)) Directory.Delete(pastaV1, recursive: true);
        }
    }
}
