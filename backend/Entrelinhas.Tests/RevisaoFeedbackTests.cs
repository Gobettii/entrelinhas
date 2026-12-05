using System.Text;
using System.Text.Json.Nodes;
using Entrelinhas.Api.Services.Chatbot;
using Xunit;

namespace Entrelinhas.Tests;

public class RevisaoFeedbackTests : IDisposable
{
    private readonly List<string> _pastas = new();

    public void Dispose()
    {
        foreach (var p in _pastas.Where(Directory.Exists)) Directory.Delete(p, recursive: true);
    }

    private string Pasta()
    {
        var p = Path.Combine(Path.GetTempPath(), "entrelinhas-revisao-" + Guid.NewGuid());
        _pastas.Add(p);
        Directory.CreateDirectory(p);
        return p;
    }

    // ---------- Exportação: feedback-revisao.csv ----------

    private static RegistroFeedback Registro(int id, string? versao, string pergunta, string resposta, bool util = true) =>
        new(id, id, "S003", versao, util, "recomendacao", pergunta, resposta,
            ChatService.SerializarContexto(new[]
            {
                new MensagemPrompt("system", PromptBuilder.MensagemSistema),
                new MensagemPrompt("user", $"Cliente: S003\nPreferências: nenhuma\nHistórico de compras: nenhum\nPergunta: {pergunta}")
            }),
            "{\"tipo\":\"recomendacao\",\"resposta\":\"Sugiro {{livro:1}}.\",\"livros\":[1],\"criterios\":{}}", "ok");

    [Fact]
    public async Task Exportar_GravaCsvComBomUmaLinhaPorElegivelNaOrdemDoJsonl()
    {
        var pasta = Path.Combine(Pasta(), "saida");
        var registros = new[]
        {
            Registro(7, null, "Tem livro \"bom\"; curto?", "Sugiro O Hobbit,\nde J.R.R. Tolkien."),       // escape: aspas, ; e quebra
            Registro(3, "entrelinhas-rec:v1", "Qual livro você me indica?", "Sugiro Duna, de Frank Herbert."),
            Registro(9, null, "Não gostei", "Resposta", util: false)                                     // não útil: fora do CSV
        };

        await FeedbackExportador.ExportarAsync(registros, pasta, new HashSet<string>(), "segredo", DateTime.UtcNow);

        var bytes = File.ReadAllBytes(Path.Combine(pasta, FeedbackExportador.ArquivoRevisaoCsv));
        Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, bytes.Take(3));
        var linhas = CsvTexto.Ler(Encoding.UTF8.GetString(bytes));
        Assert.Equal(FeedbackExportador.CabecalhoRevisaoCsv, string.Join(';', linhas[0].Campos));

        var dados = linhas.Skip(1).Select(l => l.Campos).ToList();
        var idsJsonl = File.ReadAllLines(Path.Combine(pasta, FeedbackExportador.ArquivoRevisao))
            .Select(l => JsonNode.Parse(l)!["feedbackId"]!.GetValue<int>()).ToList();
        Assert.Equal(idsJsonl.Select(i => i.ToString()), dados.Select(d => d[0])); // mesma ordem do jsonl
        Assert.Equal(new[] { "3", "7" }, dados.Select(d => d[0]));                   // ordem por mensagem; não útil fora

        var semModelo = dados.Single(d => d[0] == "7");
        Assert.Equal(new[] { "7", "sem-modelo", "recomendacao", "Tem livro \"bom\"; curto?", "Sugiro O Hobbit,\nde J.R.R. Tolkien.", "", "" }, semModelo);
        Assert.Equal("entrelinhas-rec:v1", dados.Single(d => d[0] == "3")[1]);
    }

    [Theory]
    [InlineData("simples", "simples")]
    [InlineData("com;ponto e vírgula", "\"com;ponto e vírgula\"")]
    [InlineData("com \"aspas\"", "\"com \"\"aspas\"\"\"")]
    [InlineData("duas\nlinhas", "\"duas\nlinhas\"")]
    public void Csv_EscapaNoPadrao(string valor, string esperado)
    {
        Assert.Equal(esperado, CsvTexto.Campo(valor));
        Assert.Equal(valor, CsvTexto.Ler("a;" + CsvTexto.Campo(valor) + "\n")[0].Campos[1]);
    }

    // ---------- --aplicar-revisao ----------

    private static string Jsonl(params int[] ids) => string.Concat(ids.Select(id =>
        new JsonObject
        {
            ["feedbackId"] = id, ["mensagemId"] = id * 10, ["clientePseudonimo"] = "abc123", ["versaoModelo"] = "sem-modelo",
            ["tipo"] = "recomendacao", ["pergunta"] = $"pergunta {id}", ["resposta"] = "Sugiro O Hobbit, de J.R.R. Tolkien.",
            ["messages"] = new JsonArray(new JsonObject { ["role"] = "system", ["content"] = "s" }, new JsonObject { ["role"] = "user", ["content"] = "Pergunta: é?" }),
            ["aprovado"] = false, ["revisor"] = "", ["observacao"] = ""
        }.ToJsonString() + "\n"));

    private static string Planilha(params string[] linhas) =>
        "﻿" + FeedbackExportador.CabecalhoRevisaoCsv + "\r\n" + string.Join("\r\n", linhas) + "\r\n";

    private static string L(int id, string aprovado, string observacao = "") => $"{id};sem-modelo;recomendacao;pergunta {id};resposta;{aprovado};{observacao}";

    [Fact]
    public void Aplicar_SimNaoEVazioComAcentosEMaiusculas()
    {
        var csv = Planilha(L(1, "sim"), L(2, "Não"), L(3, ""), L(4, "SIM", "boa resposta"), L(5, "NAO", "texto estranho"));

        var saida = RevisaoFeedback.Aplicar(csv, Jsonl(1, 2, 3, 4, 5), "Matheus", out var r);

        Assert.Equal((5, 2, 2, 1, 0), (r.Linhas, r.Aprovadas, r.NaoAprovadas, r.SemDecisao, r.ForaDoCsv));
        var nos = saida.Split('\n').Where(l => l.Length > 0).Select(l => JsonNode.Parse(l)!.AsObject()).ToList();
        Assert.Equal(new[] { true, false, false, true, false }, nos.Select(n => n["aprovado"]!.GetValue<bool>()));
        Assert.Equal(new[] { "Matheus", "", "", "Matheus", "" }, nos.Select(n => n["revisor"]!.GetValue<string>()));
        Assert.Equal("boa resposta", nos[3]["observacao"]!.GetValue<string>());
        Assert.Equal("texto estranho", nos[4]["observacao"]!.GetValue<string>()); // observação preservada mesmo não aprovada
    }

    [Fact]
    public void Aplicar_NaoPerdeLinhasNemCampos()
    {
        var jsonl = Jsonl(1, 2, 3);

        var saida = RevisaoFeedback.Aplicar(Planilha(L(2, "sim")), jsonl, "Matheus", out var r);

        var antes = jsonl.Split('\n').Where(l => l.Length > 0).Select(l => JsonNode.Parse(l)!.AsObject()).ToList();
        var depois = saida.Split('\n').Where(l => l.Length > 0).Select(l => JsonNode.Parse(l)!.AsObject()).ToList();
        Assert.Equal(antes.Count, depois.Count);
        Assert.Equal(2, r.ForaDoCsv); // linhas fora da planilha ficam como estavam
        for (var i = 0; i < antes.Count; i++)
        {
            Assert.Equal(antes[i].Select(p => p.Key), depois[i].Select(p => p.Key)); // mesmos campos, na mesma ordem
            foreach (var campo in antes[i].Select(p => p.Key).Except(new[] { "aprovado", "revisor", "observacao" }))
                Assert.True(JsonNode.DeepEquals(antes[i][campo], depois[i][campo]), campo);
        }
        Assert.Equal(antes[0].ToJsonString(), depois[0].ToJsonString());
        Assert.True(depois[1]["aprovado"]!.GetValue<bool>());
    }

    [Theory]
    [InlineData("99", "não existe no jsonl")]
    [InlineData("abc", "não é um número")]
    public void Aplicar_IdInexistenteOuInvalidoEhRecusado(string id, string trecho)
    {
        var ex = Assert.Throws<InvalidOperationException>(() =>
            RevisaoFeedback.Aplicar(Planilha($"{id};sem-modelo;recomendacao;p;r;sim;"), Jsonl(1), "Matheus", out _));
        Assert.Contains(trecho, ex.Message);
    }

    [Fact]
    public void Aplicar_IdDuplicadoEhRecusado()
    {
        var ex = Assert.Throws<InvalidOperationException>(() =>
            RevisaoFeedback.Aplicar(Planilha(L(1, "sim"), L(1, "nao")), Jsonl(1), "Matheus", out _));
        Assert.Contains("feedbackId 1 repetido", ex.Message);
    }

    [Fact]
    public void Aplicar_ValorInvalidoRecusaEListaAsLinhas()
    {
        var ex = Assert.Throws<InvalidOperationException>(() =>
            RevisaoFeedback.Aplicar(Planilha(L(1, "sim"), L(2, "talvez"), L(3, "x")), Jsonl(1, 2, 3), "Matheus", out _));

        Assert.Contains("linha 3: aprovado \"talvez\" inválido", ex.Message);
        Assert.Contains("linha 4: aprovado \"x\" inválido", ex.Message);
    }

    [Fact]
    public void Aplicar_CabecalhoErradoEhRecusado()
    {
        Assert.Throws<InvalidOperationException>(() =>
            RevisaoFeedback.Aplicar("id;aprovado\n1;sim\n", Jsonl(1), "Matheus", out _));
    }

    [Fact]
    public async Task AplicarAsync_GravaArquivoNovoENuncaSobrescreve()
    {
        var pasta = Pasta();
        var jsonl = Path.Combine(pasta, FeedbackExportador.ArquivoRevisao);
        var csv = Path.Combine(pasta, FeedbackExportador.ArquivoRevisaoCsv);
        File.WriteAllText(jsonl, Jsonl(1, 2));
        File.WriteAllText(csv, Planilha(L(1, "sim"), L(2, "")));
        var original = File.ReadAllBytes(jsonl);

        var r = await RevisaoFeedback.AplicarAsync(csv, jsonl, "Matheus");

        Assert.Equal(Path.Combine(pasta, RevisaoFeedback.ArquivoRevisado), r.Arquivo);
        Assert.Equal(original, File.ReadAllBytes(jsonl));   // original intacto
        var revisado = File.ReadAllBytes(r.Arquivo);

        // Rodar de novo não sobrescreve o revisado
        await Assert.ThrowsAsync<InvalidOperationException>(() => RevisaoFeedback.AplicarAsync(csv, jsonl, "Outro"));
        Assert.Equal(revisado, File.ReadAllBytes(r.Arquivo));
        // E o revisado nunca é usado como entrada para gravar em cima de si mesmo
        await Assert.ThrowsAsync<InvalidOperationException>(() => RevisaoFeedback.AplicarAsync(csv, r.Arquivo, "Outro"));

        // O dataset v2 lê o revisado: aprovado + revisor
        var lidos = DatasetV2.LerFeedback(r.Arquivo);
        Assert.Equal(new bool?[] { true, false }, lidos.Select(f => f.Aprovado));
        Assert.Equal("Matheus", lidos[0].Revisor);
    }
}
