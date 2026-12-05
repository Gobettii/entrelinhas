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

    // Troca cada {{livro:ID}} por "Título, de Autor", lidos do banco (e nunca escritos pelo modelo).
    // Se o texto já cita o autor daquele livro (fora dos marcadores, comparação normalizada), usa só o título,
    // para não repetir: "O autor de {{livro:15}} é Frank Herbert." -> "O autor de Duna é Frank Herbert."
    public static string Renderizar(string resposta, IReadOnlyDictionary<int, LivroResumo> catalogo)
    {
        var textoSemMarcadores = TextoNormalizador.Normalizar(Marcador.Replace(resposta, " "));
        return Marcador.Replace(resposta, m =>
        {
            if (!int.TryParse(m.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var id) || !catalogo.TryGetValue(id, out var livro))
                return m.Value;
            return TextoNormalizador.ContemFrase(textoSemMarcadores, TextoNormalizador.Normalizar(livro.Autor))
                ? livro.Titulo
                : $"{livro.Titulo}, de {livro.Autor}";
        });
    }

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
