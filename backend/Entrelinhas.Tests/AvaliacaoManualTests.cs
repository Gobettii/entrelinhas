using Entrelinhas.Api.Services.Chatbot;
using Xunit;

namespace Entrelinhas.Tests;

public class AvaliacaoManualTests
{
    private const string Cabecalho = "cliente;pergunta;tipo_esperado";

    private static string Csv(params string[] linhas) => string.Join("\n", new[] { Cabecalho }.Concat(linhas));

    // ---------- Leitura e validação do CSV ----------

    [Fact]
    public void Csv_ValidoComBomECrlf()
    {
        var r = AvaliacaoManual.Interpretar("﻿" + Cabecalho + "\r\nS001;Quero um livro curto para ler no intervalo.;recomendacao\r\nS002;Quero um livro de aventura.;sem_resultados\r\n");

        Assert.True(r.Valida, string.Join(" ", r.Erros));
        Assert.Equal(new[] { "S001", "S002" }, r.Perguntas.Select(p => p.Cliente));
        Assert.Equal("Quero um livro de aventura.", r.Perguntas[1].Pergunta);
    }

    [Theory]
    [InlineData("cliente,pergunta,tipo_esperado\nS001;Oi?;duvida", "cabeçalho")]
    [InlineData(Cabecalho + "\nS001;Oi?", "3 colunas")]
    [InlineData(Cabecalho + "\nS001;Oi; tudo bem?;duvida", "3 colunas")]
    [InlineData(Cabecalho + "\nS001;Oi?;elogio", "tipo_esperado")]
    [InlineData(Cabecalho + "\nS003;Oi?;duvida", "S001 ou S002")]
    [InlineData(Cabecalho + "\nS001; ;duvida", "vazia")]
    [InlineData(Cabecalho + "\n", "nenhuma pergunta")]
    public void Csv_InvalidoDizOMotivo(string texto, string trecho)
    {
        var r = AvaliacaoManual.Interpretar(texto);

        Assert.False(r.Valida);
        Assert.Empty(r.Perguntas);
        Assert.Contains(r.Erros, e => e.Contains(trecho));
    }

    [Fact]
    public void Csv_InexistenteEhRecusado()
    {
        var ex = Assert.Throws<InvalidOperationException>(() => AvaliacaoManual.Ler(Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".csv")));
        Assert.Contains("não encontrado", ex.Message);
    }

    [Fact]
    public void Csv_InvalidoEhRecusadoNaExclusaoDoDataset()
    {
        var arquivo = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".csv");
        File.WriteAllText(arquivo, Csv("S003;Oi?;duvida"));
        try
        {
            Assert.Throws<InvalidOperationException>(() => AvaliacaoManual.PerguntasNormalizadas(arquivo));
        }
        finally
        {
            File.Delete(arquivo);
        }
    }

    // ---------- Verificação contra os datasets ----------

    private static IReadOnlyList<PerguntaAvaliacao> Manuais(params string[] perguntas) =>
        AvaliacaoManual.Interpretar(Csv(perguntas.Select(p => $"S001;{p};recomendacao").ToArray())).Perguntas;

    [Fact]
    public void Verificar_IgualIgnoraAcentoCaixaEPontuacao()
    {
        var c = AvaliacaoManual.Verificar(Manuais("Quero um livro de aventura."),
            new[] { ("pasta/treino.jsonl", "QUERO um livro de AVENTURA!"), ("pasta/treino.jsonl", "quero um livro de aventura") });

        var unica = Assert.Single(c); // a mesma pergunta normalizada na mesma origem conta uma vez
        Assert.Equal(AvaliacaoManual.Igual, unica.Tipo);
        Assert.Equal("pasta/treino.jsonl", unica.Origem);
    }

    [Fact]
    public void Verificar_ParecidaComJaccardAPartirDe08()
    {
        var c = AvaliacaoManual.Verificar(Manuais("Quero um livro de aventura."),
            new[]
            {
                ("v2/treino.jsonl", "Quero um livro de aventura agora."),   // 5/6 = 0,83
                ("v2/treino.jsonl", "Quero um livro de fantasia.")          // 4/6 = 0,67
            });

        var parecida = Assert.Single(c);
        Assert.Equal(AvaliacaoManual.Parecida, parecida.Tipo);
        Assert.Equal("Quero um livro de aventura agora.", parecida.PerguntaDataset);
        Assert.InRange(parecida.Similaridade, 0.8, 0.99);
    }

    [Fact]
    public void Verificar_PerguntaDiferenteNaoEhReportada()
    {
        Assert.Empty(AvaliacaoManual.Verificar(Manuais("Quanto custa um iPhone?"), new[] { ("p", "Qual livro você me indica?") }));
    }

    [Fact]
    public void PerguntasDoJsonl_LeALinhaPerguntaDoPrompt()
    {
        var arquivo = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".jsonl");
        var linha = DatasetExportador.LinhaTreino(new[]
        {
            new MensagemPrompt("system", "s"),
            new MensagemPrompt("user", "Cliente: S003\nPreferências: nenhuma\nPergunta: Quero um livro de aventura."),
            new MensagemPrompt("assistant", "{}")
        });
        File.WriteAllText(arquivo, linha + "\n");
        try
        {
            Assert.Equal(new[] { "Quero um livro de aventura." }, AvaliacaoManual.PerguntasDoJsonl(arquivo));
        }
        finally
        {
            File.Delete(arquivo);
        }
    }

    [Fact]
    public void PerguntasReservadasNaoEstaoNoDatasetV1()
    {
        // As duas perguntas do teste ao vivo não aparecem (nem parecidas) no treino da v1 gerado pelo seed
        var (catalogo, clientes, vendidos) = CenarioDataset.Criar();
        var v1 = GeradorDataset.Gerar(catalogo, clientes, vendidos, CenarioDataset.Opcoes());
        var doDataset = v1.Treino.Concat(v1.Avaliacao).Select(e => ("v1", e.Contexto.Pergunta));

        Assert.Empty(AvaliacaoManual.Verificar(Manuais(BancoPerguntas.PerguntasReservadasAvaliacao.ToArray()), doDataset)
            .Where(c => c.Tipo == AvaliacaoManual.Igual));
    }

    // ---------- Exclusão do feedback no dataset v2 ----------

    [Fact]
    public void V2_FeedbackComPerguntaDaAvaliacaoManualEhExcluidoEContado()
    {
        var (catalogo, clientes, vendidos) = CenarioDataset.Criar();
        var opcoes = CenarioDataset.Opcoes();
        var pastaV1 = CenarioDataset.PastaTemporaria("v1-avaliacao");
        try
        {
            DatasetExportador.ExportarAsync(GeradorDataset.Gerar(catalogo, clientes, vendidos, opcoes), clientes, pastaV1, opcoes,
                CenarioDataset.Segredo, new DateTime(2026, 11, 21, 4, 0, 0, DateTimeKind.Utc)).GetAwaiter().GetResult();
            var anterior = DatasetV2.LerAnterior(pastaV1);

            FeedbackRevisado Fb(int id, string pergunta)
            {
                var c = clientes.Single(x => x.Codigo == "S004");
                var e = GeradorDataset.Responder(TipoPergunta.ForaDoTema, catalogo, c, c.Compras, vendidos, new Random(id),
                    FeedbackSeedDados.Variado, _ => pergunta)!;
                return new FeedbackRevisado(id, DatasetExportador.Pseudonimo(CenarioDataset.Segredo, "S004"), true, "Matheus",
                    e.Contexto.Pergunta, e.Validacao.TextoFinal, PromptBuilder.MontarComResposta(e.Contexto, e.RespostaJson));
            }

            var reservadas = new HashSet<string> { TextoNormalizador.Normalizar("Quero um livro curto para ler no intervalo.") };
            var feedback = new[] { Fb(1, "quero um livro CURTO para ler no intervalo"), Fb(2, "Quanto custa um iPhone?") };

            var r = DatasetV2.Combinar(anterior, opcoes, GeradorDataset.Gerar(catalogo, clientes, vendidos, opcoes),
                Array.Empty<ExemploTreino>(), feedback, CenarioDataset.Segredo, 34, 0, DateTime.UtcNow, null, reservadas);

            Assert.Equal(1, r.Manifesto.Feedback.ExcluidosPorAvaliacaoManual);
            Assert.Equal(new[] { 2 }, r.Manifesto.Feedback.Incluidos);
            Assert.DoesNotContain("Pergunta: quero um livro CURTO", r.TreinoTexto);
        }
        finally
        {
            if (Directory.Exists(pastaV1)) Directory.Delete(pastaV1, recursive: true);
        }
    }
}
