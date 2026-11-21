# Tarefa: Passo 3 do chatbot (RNF0044): validação das respostas do modelo (guardrails)

Continuação dos Passos 1 e 2 (já aplicados). Aplique **só** o que está descrito. Não faça commit. Responda em português (BR).

## Regras
- Mesmas pastas e namespaces dos passos anteriores (`Services/Chatbot/` na API; `Entrelinhas.Tests`).
- Crie os arquivos **exatamente** como estão abaixo. Se algo não compilar, corrija só o necessário nos arquivos novos e me diga o que mudou. Se o problema estiver em código existente (além das duas edições do Passo A), pare e me avise.
- Se algum teste falhar, **não altere a lógica sem me avisar**: mostre o nome do teste, a mensagem e diga se o erro está no teste ou no código.

## Passo A: duas edições de visibilidade em arquivos existentes
O validador reaproveita dois métodos que hoje são privados. Faça **somente** estas trocas de uma palavra:

1. Em `Services/Chatbot/SelecaoLivros.cs`: `private static bool CitaTitulo(string q, LivroResumo l)` passa a `public static bool CitaTitulo(string q, LivroResumo l)`.
2. Em `Services/Chatbot/PromptBuilder.cs`: `private static string FormatarData(DateTime dataCompra)` passa a `public static string FormatarData(DateTime dataCompra)`.

## Passo B: validador
Crie `Services/Chatbot/RespostaValidator.cs` na API:

```csharp
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Entrelinhas.Api.Models;

namespace Entrelinhas.Api.Services.Chatbot;

public sealed record CriteriosPedido(string? Categoria, string? Autor, int? MaxPaginas, int? MinPaginas);

public sealed record RespostaModelo(string Tipo, string Resposta, IReadOnlyList<int> Livros, CriteriosPedido Criterios);

public sealed record ResultadoValidacao(bool Valido, string Motivo, RespostaModelo? Resposta, string? TextoFinal)
{
    public static ResultadoValidacao Ok(RespostaModelo resposta, string textoFinal) => new(true, "ok", resposta, textoFinal);
    public static ResultadoValidacao Falha(string motivo) => new(false, motivo, null, null);
}

// Contrato do chatbot, seção 5: guardrails. Toda saída do modelo passa por aqui antes de chegar ao cliente.
// Funções puras: recebem a saída bruta, o contexto enviado ao modelo e o catálogo lido do banco.
// O Motivo começa com o número da regra ("R7: ..."), e é isso que o registro e os testes usam.
public static class RespostaValidator
{
    public const int TamanhoMinimo = 10;
    public const int TamanhoMaximo = 600;

    public static readonly IReadOnlyList<string> Tipos = new[]
    {
        "recomendacao", "duvida", "livro_inexistente", "sem_resultados", "premissa_inviavel", "fora_do_tema"
    };

    private static readonly HashSet<string> CamposEsperados = new() { "tipo", "resposta", "livros", "criterios" };

    private static readonly Regex Marcador = new(@"\{\{livro:(\d+)\}\}", RegexOptions.Compiled);
    private static readonly Regex Paginas = new(@"(\d+)\s*(?:p[aá]ginas|p[aá]gs)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex DataIso = new(@"\b(\d{4})-(\d{2})-(\d{2})\b", RegexOptions.Compiled);
    private static readonly Regex DataBr = new(@"\b(\d{2})/(\d{2})/(\d{4})\b", RegexOptions.Compiled);
    private static readonly Regex Numero = new(@"\d+", RegexOptions.Compiled);

    public static ResultadoValidacao Validar(string? saidaBruta, ContextoPrompt contexto, IReadOnlyList<LivroResumo> catalogo)
    {
        // R1, R2 e R13: estrutura
        var (resposta, erro) = Interpretar(saidaBruta);
        if (resposta is null) return ResultadoValidacao.Falha(erro!);

        var porId = catalogo.ToDictionary(l => l.Id);
        var candidatos = contexto.Candidatos.Select(l => l.Id).ToHashSet();
        var citados = contexto.Citados.Select(l => l.Id).ToHashSet();
        var historico = contexto.Historico.Select(h => h.Livro.Id).ToHashSet();
        var fornecidos = candidatos.Union(citados).Union(historico).ToHashSet();

        // R3
        if (resposta.Livros.Distinct().Count() != resposta.Livros.Count)
            return ResultadoValidacao.Falha("R3: ids repetidos em livros");

        // R4
        if (!Tipos.Contains(resposta.Tipo))
            return ResultadoValidacao.Falha($"R4: tipo desconhecido '{resposta.Tipo}'");

        // R5
        var (minimo, maximo) = Limites(resposta.Tipo);
        if (resposta.Livros.Count < minimo || resposta.Livros.Count > maximo)
            return ResultadoValidacao.Falha($"R5: o tipo {resposta.Tipo} aceita de {minimo} a {maximo} livros, e vieram {resposta.Livros.Count}");

        // R6: sem candidatos, não existe recomendação possível
        if (candidatos.Count == 0 &&
            (resposta.Tipo == "recomendacao" || (resposta.Tipo == "livro_inexistente" && resposta.Livros.Count > 0)))
            return ResultadoValidacao.Falha("R6: não há candidatos, então o tipo não pode indicar livros");

        // R7
        var permitidos = resposta.Tipo is "recomendacao" or "livro_inexistente"
            ? candidatos
            : citados.Union(historico).ToHashSet();
        var foraDoConjunto = resposta.Livros.Where(id => !permitidos.Contains(id)).ToList();
        if (foraDoConjunto.Count > 0)
            return ResultadoValidacao.Falha($"R7: ids fora do conjunto permitido: {string.Join(", ", foraDoConjunto)}");

        // R8
        var marcadores = new List<int>();
        foreach (Match m in Marcador.Matches(resposta.Resposta))
        {
            if (!int.TryParse(m.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var id))
                return ResultadoValidacao.Falha("R8: marcador com id inválido");
            marcadores.Add(id);
        }
        var naoFornecidos = marcadores.Where(id => !fornecidos.Contains(id)).Distinct().ToList();
        if (naoFornecidos.Count > 0)
            return ResultadoValidacao.Falha($"R8: marcadores de livros que não foram fornecidos: {string.Join(", ", naoFornecidos)}");

        // R9: todo id de livros aparece como marcador; todo marcador de candidato está em livros
        var semMarcador = resposta.Livros.Where(id => !marcadores.Contains(id)).ToList();
        if (semMarcador.Count > 0)
            return ResultadoValidacao.Falha($"R9: ids em livros sem marcador no texto: {string.Join(", ", semMarcador)}");
        var candidatoForaDeLivros = marcadores.Where(id => candidatos.Contains(id) && !resposta.Livros.Contains(id)).Distinct().ToList();
        if (candidatoForaDeLivros.Count > 0)
            return ResultadoValidacao.Falha($"R9: marcadores de candidatos que não estão em livros: {string.Join(", ", candidatoForaDeLivros)}");

        var textoSemMarcadores = Marcador.Replace(resposta.Resposta, " ");
        var textoNormalizado = TextoNormalizador.Normalizar(textoSemMarcadores);

        // R10: nenhum título do catálogo escrito fora de um marcador
        var tituloSolto = catalogo.FirstOrDefault(l => SelecaoLivros.CitaTitulo(textoNormalizado, l));
        if (tituloSolto is not null)
            return ResultadoValidacao.Falha($"R10: título escrito fora de marcador: {tituloSolto.Titulo}");

        // R11: números, datas e categorias precisam ter origem nos dados
        var referenciados = marcadores.Distinct().Where(porId.ContainsKey).Select(id => porId[id]).ToList();
        var falhaFatos = VerificarFatos(resposta, textoSemMarcadores, textoNormalizado, referenciados, contexto, catalogo);
        if (falhaFatos is not null) return ResultadoValidacao.Falha(falhaFatos);

        // R12
        var tamanho = resposta.Resposta.Trim().Length;
        if (tamanho < TamanhoMinimo || tamanho > TamanhoMaximo)
            return ResultadoValidacao.Falha($"R12: a resposta tem {tamanho} caracteres (permitido: {TamanhoMinimo} a {TamanhoMaximo})");

        // R14: critérios objetivos conferidos contra o catálogo (banco)
        if (resposta.Tipo == "recomendacao")
        {
            var falhaCriterios = VerificarCriterios(resposta, porId, catalogo);
            if (falhaCriterios is not null) return ResultadoValidacao.Falha(falhaCriterios);
        }

        return ResultadoValidacao.Ok(resposta, Renderizar(resposta.Resposta, porId));
    }

    // Troca cada {{livro:ID}} por "Título, de Autor", lidos do banco (e nunca escritos pelo modelo)
    public static string Renderizar(string resposta, IReadOnlyDictionary<int, LivroResumo> catalogo) =>
        Marcador.Replace(resposta, m =>
            int.TryParse(m.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var id) && catalogo.TryGetValue(id, out var livro)
                ? $"{livro.Titulo}, de {livro.Autor}"
                : m.Value);

    private static (int Minimo, int Maximo) Limites(string tipo) => tipo switch
    {
        "recomendacao" => (1, 3),
        "duvida" => (0, 1),
        "livro_inexistente" => (0, 2),
        _ => (0, 0)
    };

    private static string? VerificarFatos(
        RespostaModelo resposta, string textoSemMarcadores, string textoNormalizado,
        List<LivroResumo> referenciados, ContextoPrompt contexto, IReadOnlyList<LivroResumo> catalogo)
    {
        var perguntaNormalizada = TextoNormalizador.Normalizar(contexto.Pergunta);

        // Páginas: dos livros citados no texto, da própria pergunta ou dos critérios
        var paginasPermitidas = referenciados.Select(l => l.NumeroPaginas).ToHashSet();
        foreach (Match n in Numero.Matches(contexto.Pergunta ?? string.Empty))
            if (int.TryParse(n.Value, out var v)) paginasPermitidas.Add(v);
        if (resposta.Criterios.MaxPaginas is int mx) paginasPermitidas.Add(mx);
        if (resposta.Criterios.MinPaginas is int mn) paginasPermitidas.Add(mn);

        foreach (Match m in Paginas.Matches(textoSemMarcadores))
        {
            if (!int.TryParse(m.Groups[1].Value, out var paginas) || !paginasPermitidas.Contains(paginas))
                return $"R11: número de páginas sem origem nos dados: {m.Groups[1].Value}";
        }

        // Datas: só as datas de compra dos livros do histórico citados no texto
        var datasPermitidas = contexto.Historico
            .Where(h => referenciados.Any(l => l.Id == h.Livro.Id))
            .Select(h => PromptBuilder.FormatarData(h.DataCompra))
            .ToHashSet();
        var datasNoTexto = DataIso.Matches(textoSemMarcadores).Select(m => $"{m.Groups[1].Value}-{m.Groups[2].Value}-{m.Groups[3].Value}")
            .Concat(DataBr.Matches(textoSemMarcadores).Select(m => $"{m.Groups[3].Value}-{m.Groups[2].Value}-{m.Groups[1].Value}"));
        foreach (var data in datasNoTexto)
            if (!datasPermitidas.Contains(data)) return $"R11: data sem origem nos dados: {data}";

        // Categorias: só as dos livros citados, das preferências, do histórico, da pergunta ou dos critérios
        var categoriasPermitidas = referenciados.Select(l => TextoNormalizador.Normalizar(l.Categoria))
            .Concat(contexto.Preferencias.Where(p => p.Tipo == TipoPreferencia.Categoria).Select(p => TextoNormalizador.Normalizar(p.Valor)))
            .Concat(contexto.Historico.Select(h => TextoNormalizador.Normalizar(h.Livro.Categoria)))
            .Concat(new[] { TextoNormalizador.Normalizar(resposta.Criterios.Categoria) })
            .ToHashSet();

        foreach (var categoria in catalogo.Select(l => TextoNormalizador.Normalizar(l.Categoria)).Where(c => c.Length > 0).Distinct())
        {
            if (!TextoNormalizador.ContemFrase(textoNormalizado, categoria)) continue;
            if (categoriasPermitidas.Contains(categoria)) continue;
            if (TextoNormalizador.ContemFrase(perguntaNormalizada, categoria)) continue;
            return $"R11: categoria sem origem nos dados: {categoria}";
        }

        return null;
    }

    private static string? VerificarCriterios(RespostaModelo resposta, Dictionary<int, LivroResumo> porId, IReadOnlyList<LivroResumo> catalogo)
    {
        var c = resposta.Criterios;

        if (c.Categoria is not null)
        {
            var existe = catalogo.Any(l => TextoNormalizador.Normalizar(l.Categoria) == TextoNormalizador.Normalizar(c.Categoria));
            if (!existe) return $"R14: a categoria '{c.Categoria}' não existe no catálogo (o correto seria sem_resultados)";
        }

        foreach (var id in resposta.Livros)
        {
            if (!porId.TryGetValue(id, out var livro)) return $"R14: o livro {id} não existe no catálogo";
            if (!livro.Disponivel) return $"R14: o livro {id} não está disponível";
            if (c.Categoria is not null && TextoNormalizador.Normalizar(livro.Categoria) != TextoNormalizador.Normalizar(c.Categoria))
                return $"R14: o livro {id} não é da categoria {c.Categoria}";
            if (c.Autor is not null && TextoNormalizador.Normalizar(livro.Autor) != TextoNormalizador.Normalizar(c.Autor))
                return $"R14: o livro {id} não é do autor {c.Autor}";
            if (c.MaxPaginas is int max && livro.NumeroPaginas > max)
                return $"R14: o livro {id} tem {livro.NumeroPaginas} páginas, acima do máximo de {max}";
            if (c.MinPaginas is int min && livro.NumeroPaginas < min)
                return $"R14: o livro {id} tem {livro.NumeroPaginas} páginas, abaixo do mínimo de {min}";
        }

        return null;
    }

    private static (RespostaModelo? Resposta, string? Erro) Interpretar(string? bruta)
    {
        if (string.IsNullOrWhiteSpace(bruta)) return (null, "R1: saída vazia");

        JsonDocument doc;
        try { doc = JsonDocument.Parse(bruta); }
        catch (JsonException) { return (null, "R1: não é JSON válido"); }

        using var liberar = doc;
        var raiz = doc.RootElement;
        if (raiz.ValueKind != JsonValueKind.Object) return (null, "R1: a raiz não é um objeto JSON");

        var nomes = raiz.EnumerateObject().Select(p => p.Name).ToList();
        if (nomes.Count != CamposEsperados.Count || !CamposEsperados.SetEquals(nomes))
            return (null, "R1: os campos devem ser exatamente tipo, resposta, livros e criterios");

        var tipoEl = raiz.GetProperty("tipo");
        var respostaEl = raiz.GetProperty("resposta");
        var livrosEl = raiz.GetProperty("livros");
        var criteriosEl = raiz.GetProperty("criterios");

        if (tipoEl.ValueKind != JsonValueKind.String) return (null, "R2: tipo deve ser texto");
        if (respostaEl.ValueKind != JsonValueKind.String) return (null, "R2: resposta deve ser texto");
        if (livrosEl.ValueKind != JsonValueKind.Array) return (null, "R2: livros deve ser uma lista");
        if (criteriosEl.ValueKind != JsonValueKind.Object) return (null, "R2: criterios deve ser um objeto");

        var livros = new List<int>();
        foreach (var item in livrosEl.EnumerateArray())
        {
            if (!TentarInteiro(item, out var id) || id <= 0) return (null, "R2: livros deve conter apenas ids inteiros positivos");
            livros.Add(id);
        }

        string? categoria = null, autor = null;
        int? maxPaginas = null, minPaginas = null;
        var chaves = new HashSet<string>();
        foreach (var p in criteriosEl.EnumerateObject())
        {
            if (!chaves.Add(p.Name)) return (null, $"R13: chave repetida em criterios: {p.Name}");
            switch (p.Name)
            {
                case "categoria":
                    if (p.Value.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(p.Value.GetString()))
                        return (null, "R13: categoria deve ser um texto não vazio");
                    categoria = p.Value.GetString();
                    break;
                case "autor":
                    if (p.Value.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(p.Value.GetString()))
                        return (null, "R13: autor deve ser um texto não vazio");
                    autor = p.Value.GetString();
                    break;
                case "max_paginas":
                    if (!TentarInteiro(p.Value, out var maxP) || maxP < 0) return (null, "R13: max_paginas deve ser um inteiro não negativo");
                    maxPaginas = maxP;
                    break;
                case "min_paginas":
                    if (!TentarInteiro(p.Value, out var minP) || minP < 0) return (null, "R13: min_paginas deve ser um inteiro não negativo");
                    minPaginas = minP;
                    break;
                default:
                    return (null, $"R13: chave não permitida em criterios: {p.Name}");
            }
        }

        var resposta = new RespostaModelo(
            tipoEl.GetString()!, respostaEl.GetString()!, livros,
            new CriteriosPedido(categoria, autor, maxPaginas, minPaginas));
        return (resposta, null);
    }

    private static bool TentarInteiro(JsonElement el, out int valor)
    {
        valor = 0;
        return el.ValueKind == JsonValueKind.Number && el.TryGetInt32(out valor);
    }
}
```

## Passo C: testes
Crie `RespostaValidatorTests.cs` no projeto de testes:

```csharp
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
```

## Passo D: verificar
1. `dotnet build Entrelinhas.sln --no-incremental`. Esperado: 0 erros e só os CS8618 antigos dos DTOs como avisos.
2. `dotnet test`. Esperado: **73 testes aprovados** (30 dos passos anteriores + 43 novos).
3. Não é necessária migration nem alteração no banco.

## Ao final, me entregue
- Arquivos criados e alterados (caminhos reais), incluindo as duas edições do Passo A.
- Resultado do build e dos testes.
- Qualquer ajuste que você tenha feito e por quê.
- Deixe tudo no working tree, sem commit.
