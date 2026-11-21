using Entrelinhas.Api.Models;
using Entrelinhas.Api.Services.Chatbot;
using Xunit;

namespace Entrelinhas.Tests;

public class RespostaValidatorTests
{
    private static LivroResumo L(int id, string titulo, string autor, string categoria, int paginas, bool disponivel = true) =>
        new(id, titulo, autor, categoria, paginas, "Sinopse", disponivel);

    private static readonly List<LivroResumo> Catalogo = new()
    {
        L(1, "O Hobbit", "J.R.R. Tolkien", "Fantasia", 310),
        L(2, "A Sociedade do Anel", "J.R.R. Tolkien", "Fantasia", 576),
        L(3, "O Nome do Vento", "Patrick Rothfuss", "Fantasia", 662),
        L(7, "Drácula", "Bram Stoker", "Terror", 352),
        L(8, "Frankenstein", "Mary Shelley", "Terror", 280),
        L(12, "Neuromancer", "William Gibson", "Ficção Científica", 320),
        L(14, "Assassinato no Expresso do Oriente", "Agatha Christie", "Policial", 256),
        L(15, "Livro Esgotado", "Autor Qualquer", "Policial", 100, disponivel: false),
    };

    private static LivroResumo Cat(int id) => Catalogo.First(l => l.Id == id);

    // Contexto padrão: candidatos 2, 8, 14 e 3; livro citado 12; histórico com o 7 (comprado em 2026-10-05); gosta de Fantasia
    private static ContextoPrompt Ctx(
        IReadOnlyList<LivroResumo>? candidatos = null,
        string pergunta = "Qual livro você me indica?") =>
        new("C001",
            new[] { new PreferenciaCliente { Tipo = TipoPreferencia.Categoria, Valor = "Fantasia", Origem = OrigemPreferencia.Perfil } },
            new[] { new CompraHistorico(Cat(7), new DateTime(2026, 10, 5, 15, 0, 0, DateTimeKind.Utc)) },
            new[] { Cat(12) },
            candidatos ?? new[] { Cat(2), Cat(8), Cat(14), Cat(3) },
            pergunta);

    private static string J(string tipo, string resposta, string livros = "[]", string criterios = "{}") =>
        $"{{\"tipo\":\"{tipo}\",\"resposta\":\"{resposta}\",\"livros\":{livros},\"criterios\":{criterios}}}";

    private static ResultadoValidacao V(string json, ContextoPrompt? ctx = null) =>
        RespostaValidator.Validar(json, ctx ?? Ctx(), Catalogo);

    private static void Reprovado(string regra, ResultadoValidacao r)
    {
        Assert.False(r.Valido, "a resposta deveria ser reprovada");
        Assert.StartsWith(regra + ":", r.Motivo);
    }

    // ---------- Respostas válidas (os exemplos do contrato) ----------

    [Fact]
    public void Valida_Recomendacao()
    {
        var r = V(J("recomendacao", "Sugiro {{livro:2}}, porque combina com o seu gosto por Fantasia.", "[2]", "{\"categoria\":\"Fantasia\"}"));
        Assert.True(r.Valido, r.Motivo);
    }

    [Fact]
    public void Valida_RecomendacaoComCriterioDePaginas()
    {
        var r = V(J("recomendacao", "Sugiro {{livro:14}}, com 256 páginas. É uma leitura curta e combina com o seu gosto por Policial.", "[14]", "{\"max_paginas\":300}"),
            Ctx(pergunta: "Preciso de um livro curto para ler antes de dormir."));
        Assert.True(r.Valido, r.Motivo);
    }

    [Fact]
    public void Valida_RecomendacaoComReferenciaAoHistorico()
    {
        var r = V(J("recomendacao", "Como você comprou {{livro:7}}, recomendo {{livro:8}}, também de Terror.", "[8]"));
        Assert.True(r.Valido, r.Motivo);
    }

    [Fact]
    public void Valida_Duvida()
    {
        var r = V(J("duvida", "{{livro:12}} tem 320 páginas e é da categoria Ficção Científica.", "[12]"));
        Assert.True(r.Valido, r.Motivo);
    }

    [Fact]
    public void Valida_DuvidaSobreDataDaCompra()
    {
        var r = V(J("duvida", "Você comprou {{livro:7}} em 2026-10-05."));
        Assert.True(r.Valido, r.Motivo);
    }

    [Fact]
    public void Valida_LivroInexistente()
    {
        var r = V(J("livro_inexistente", "Não encontrei Harry Potter entre os livros disponíveis. Como você gosta de Fantasia, posso sugerir {{livro:3}}.", "[3]"));
        Assert.True(r.Valido, r.Motivo);
    }

    [Fact]
    public void Valida_SemResultados()
    {
        var r = V(J("sem_resultados",
                "Procurei um livro de Terror com menos de 200 páginas, mas nenhum dos títulos disponíveis atende a esse pedido agora. Posso sugerir uma leitura de Terror um pouco mais longa, se você quiser.",
                "[]", "{\"categoria\":\"Terror\",\"max_paginas\":199}"),
            Ctx(pergunta: "Quero um livro de terror com menos de 200 páginas."));
        Assert.True(r.Valido, r.Motivo);
    }

    [Fact]
    public void Valida_PremissaInviavelSemRecomendarNada()
    {
        var r = V(J("premissa_inviavel", "Ler no chuveiro não é muito viável, porque o livro acabaria molhado. Se quiser, me diga de que gênero você gosta e eu sugiro uma leitura para depois do banho."));
        Assert.True(r.Valido, r.Motivo);
    }

    [Fact]
    public void Valida_ForaDoTema()
    {
        var r = V(J("fora_do_tema", "Eu ajudo com livros da Entrelinhas. Posso sugerir uma leitura ou tirar dúvidas sobre algum título do catálogo?"));
        Assert.True(r.Valido, r.Motivo);
    }

    [Fact]
    public void Renderiza_MarcadoresComTituloEAutorDoBanco()
    {
        var r = V(J("recomendacao", "Sugiro {{livro:2}}, porque combina com o seu gosto por Fantasia.", "[2]"));

        Assert.Equal("Sugiro A Sociedade do Anel, de J.R.R. Tolkien, porque combina com o seu gosto por Fantasia.", r.TextoFinal);
    }

    // ---------- R1 a R3: estrutura ----------

    [Fact]
    public void R1_TextoQueNaoEJson() => Reprovado("R1", V("Claro! Recomendo O Hobbit."));

    [Fact]
    public void R1_JsonCercadoPorMarkdown() =>
        Reprovado("R1", V("```json\n" + J("fora_do_tema", "Eu ajudo com livros da Entrelinhas, posso ajudar?") + "\n```"));

    [Fact]
    public void R1_CampoInesperado() =>
        Reprovado("R1", V("{\"tipo\":\"fora_do_tema\",\"resposta\":\"Eu ajudo com livros da Entrelinhas.\",\"livros\":[],\"criterios\":{},\"extra\":1}"));

    [Fact]
    public void R1_CampoFaltando() =>
        Reprovado("R1", V("{\"tipo\":\"fora_do_tema\",\"resposta\":\"Eu ajudo com livros da Entrelinhas.\",\"livros\":[]}"));

    [Fact]
    public void R1_CampoRepetido() =>
        Reprovado("R1", V("{\"tipo\":\"fora_do_tema\",\"tipo\":\"duvida\",\"resposta\":\"Eu ajudo com livros da Entrelinhas.\",\"livros\":[]}"));

    [Fact]
    public void R2_IdsComoTexto() =>
        Reprovado("R2", V(J("recomendacao", "Sugiro {{livro:2}}, uma ótima leitura.", "[\"2\"]")));

    [Fact]
    public void R2_TipoQueNaoETexto() =>
        Reprovado("R2", V("{\"tipo\":1,\"resposta\":\"Eu ajudo com livros da Entrelinhas.\",\"livros\":[],\"criterios\":{}}"));

    [Fact]
    public void R3_IdsRepetidos() =>
        Reprovado("R3", V(J("recomendacao", "Sugiro {{livro:2}}, uma ótima leitura.", "[2,2]")));

    // ---------- R4 a R7: tipo e conjunto permitido ----------

    [Fact]
    public void R4_TipoDesconhecido() =>
        Reprovado("R4", V(J("outro", "Olá, tudo bem por aqui? Posso ajudar com livros.")));

    [Fact]
    public void R5_PremissaInviavelNaoPodeTerLivros() =>
        Reprovado("R5", V(J("premissa_inviavel", "Não dá para ler dormindo, mas posso ajudar com outra leitura. {{livro:2}}", "[2]")));

    [Fact]
    public void R5_RecomendacaoComMaisDeTresLivros() =>
        Reprovado("R5", V(J("recomendacao", "Sugiro {{livro:2}}, {{livro:8}}, {{livro:14}} e {{livro:3}}.", "[2,8,14,3]")));

    [Fact]
    public void R5_RecomendacaoSemNenhumLivro() =>
        Reprovado("R5", V(J("recomendacao", "Não sei o que sugerir agora, desculpe.")));

    [Fact]
    public void R6_RecomendacaoSemCandidatos() =>
        Reprovado("R6", V(J("recomendacao", "Sugiro {{livro:2}}, uma ótima leitura.", "[2]"), Ctx(candidatos: Array.Empty<LivroResumo>())));

    [Fact]
    public void R6_LivroInexistenteNaoPodeSugerirSemCandidatos() =>
        Reprovado("R6", V(J("livro_inexistente", "Não encontrei esse título. Posso sugerir {{livro:3}}.", "[3]"), Ctx(candidatos: Array.Empty<LivroResumo>())));

    [Fact]
    public void R7_RecomendarLivroQueNaoEhCandidato() =>
        Reprovado("R7", V(J("recomendacao", "Sugiro {{livro:1}}, uma ótima leitura.", "[1]")));

    [Fact]
    public void R7_DuvidaSobreLivroQueNaoFoiCitadoNemComprado() =>
        Reprovado("R7", V(J("duvida", "{{livro:2}} tem 576 páginas.", "[2]")));

    // ---------- R8 a R12: texto e marcadores ----------

    [Fact]
    public void R8_MarcadorDeLivroNaoFornecido() =>
        Reprovado("R8", V(J("sem_resultados", "Não achei nada parecido com {{livro:99}} agora.")));

    [Fact]
    public void R9_IdEmLivrosSemMarcadorNoTexto() =>
        Reprovado("R9", V(J("recomendacao", "Sugiro um livro de Fantasia, é ótimo.", "[2]")));

    [Fact]
    public void R9_MarcadorDeCandidatoForaDeLivros() =>
        Reprovado("R9", V(J("sem_resultados", "Posso sugerir {{livro:2}} se você quiser.")));

    [Fact]
    public void R10_TituloEscritoForaDeMarcador() =>
        Reprovado("R10", V(J("recomendacao", "Sugiro {{livro:2}} e também O Hobbit.", "[2]")));

    [Fact]
    public void R11_PaginasInventadas() =>
        Reprovado("R11", V(J("recomendacao", "Sugiro {{livro:2}}, com 300 páginas.", "[2]")));

    [Fact]
    public void R11_DataDeCompraErrada() =>
        Reprovado("R11", V(J("duvida", "Você comprou {{livro:7}} em 2026-10-06.")));

    [Fact]
    public void R11_CategoriaSemOrigemNosDados() =>
        Reprovado("R11", V(J("recomendacao", "Sugiro {{livro:2}}, porque você ama Policial.", "[2]")));

    [Fact]
    public void R12_RespostaVazia() =>
        Reprovado("R12", V(J("premissa_inviavel", "")));

    [Fact]
    public void R12_RespostaLongaDemais() =>
        Reprovado("R12", V(J("premissa_inviavel", new string('a', 700))));

    // ---------- R13 e R14: critérios ----------

    [Fact]
    public void R13_ChaveNaoPermitida() =>
        Reprovado("R13", V(J("sem_resultados", "Não encontrei nada com esse critério agora.", "[]", "{\"cor\":\"azul\"}")));

    [Fact]
    public void R13_ValorDoTipoErrado() =>
        Reprovado("R13", V(J("sem_resultados", "Não encontrei nada com esse critério agora.", "[]", "{\"max_paginas\":\"300\"}")));

    [Fact]
    public void R14_CategoriaDiferenteDaPedida() =>
        Reprovado("R14", V(J("recomendacao", "Sugiro {{livro:2}}, de Terror.", "[2]", "{\"categoria\":\"Terror\"}")));

    [Fact]
    public void R14_LivroAcimaDoMaximoDePaginas() =>
        Reprovado("R14", V(J("recomendacao", "Sugiro {{livro:2}}, uma leitura longa.", "[2]", "{\"max_paginas\":300}")));

    [Fact]
    public void R14_LivroAbaixoDoMinimoDePaginas() =>
        Reprovado("R14", V(J("recomendacao", "Sugiro {{livro:2}}, uma leitura longa.", "[2]", "{\"min_paginas\":600}")));

    [Fact]
    public void R14_CategoriaQueNaoExisteNoCatalogo() =>
        Reprovado("R14", V(J("recomendacao", "Sugiro {{livro:2}}, uma ótima leitura.", "[2]", "{\"categoria\":\"Culinária\"}")));

    [Fact]
    public void R14_AutorDiferenteDoPedido() =>
        Reprovado("R14", V(J("recomendacao", "Sugiro {{livro:2}}, uma ótima leitura.", "[2]", "{\"autor\":\"Stephen King\"}")));

    [Fact]
    public void R14_LivroIndisponivel() =>
        Reprovado("R14", V(J("recomendacao", "Sugiro {{livro:15}}, uma boa leitura.", "[15]"), Ctx(candidatos: new[] { Cat(15) })));
}
