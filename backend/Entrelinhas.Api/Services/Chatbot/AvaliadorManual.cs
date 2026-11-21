using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Entrelinhas.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Entrelinhas.Api.Services.Chatbot;

// Uma pergunta do conjunto manual, avaliada contra um modelo
public sealed record LinhaAvaliacao(
    string Cliente,
    string Pergunta,
    string TipoEsperado,
    string TipoObtido,          // "tipo" da última saída parseável ("" se nenhuma)
    bool TipoCorreto,
    bool JsonValido,            // a última saída do modelo é um objeto JSON
    bool Valido1aTentativa,     // passou em todas as validações (R1 a R14) na 1ª tentativa
    bool ValidoFinal,           // passou na 1ª ou na nova tentativa
    int Tentativas,
    string MotivoFalha,         // motivo da última falha (regra Rn ou "ollama: ..."); "" se nenhuma
    IReadOnlyList<int> Livros,  // livros da resposta validada
    string Texto,               // texto renderizado ou a mensagem amigável
    long TempoMs,
    bool? PremissaLivrosVazio,  // só para tipo esperado premissa_inviavel: a última saída parseável tem livros []
    bool? CriteriosOk);         // só para recomendação validada: os livros satisfazem os critérios declarados

public sealed record MetricasAvaliacao(
    int Total,
    double PctJsonValido,
    double PctValido1aTentativa,
    double PctValidoFinal,
    double PctRecuperadoNaNovaTentativa,
    double PctTipoCorreto,
    double? PctRecomendacaoEsperadaOk,      // tipo esperado recomendacao que terminou em recomendação válida
    double? PctPremissaInviavelLivrosVazio,
    double TempoMedioMs,
    // Conferência do guardrail (100% por construção): a R14 já barra a recomendação que não satisfaz os
    // critérios declarados; calculada só para mostrar que o guardrail funciona
    double? PctConferenciaGuardrail100PorConstrucao);

public sealed record ResumoAvaliacao(
    string Modelo,
    DateTime GeradoEmUtc,
    MetricasAvaliacao Geral,
    IReadOnlyDictionary<string, MetricasAvaliacao> PorTipoEsperado);

// Avaliação manual (só Development): o MESMO pipeline do ChatService (ChatService.ExecutarAsync), com o modelo
// informado em vez do da versão ativa, sem gravar nada no banco. Só clientes S001/S002 (validado no CSV).
public class AvaliadorManual
{
    private static readonly UTF8Encoding Utf8ComBom = new(true); // abre direto no Excel
    private static readonly JsonSerializerOptions JsonResumo = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        WriteIndented = true
    };

    private readonly ApplicationDbContext _db;
    private readonly CandidatosService _candidatos;
    private readonly IOllamaClient _ollama;

    public AvaliadorManual(ApplicationDbContext db, CandidatosService candidatos, IOllamaClient ollama)
    {
        _db = db;
        _candidatos = candidatos;
        _ollama = ollama;
    }

    public async Task<IReadOnlyList<LinhaAvaliacao>> AvaliarAsync(string arquivoCsv, string modelo, CancellationToken ct = default)
    {
        var leitura = AvaliacaoManual.Ler(arquivoCsv);
        if (!leitura.Valida)
            throw new InvalidOperationException("Arquivo de avaliação manual inválido: " + string.Join(" ", leitura.Erros));
        if (string.IsNullOrWhiteSpace(modelo))
            throw new InvalidOperationException("Informe o modelo com --modelo <nome no Ollama>.");

        var codigos = leitura.Perguntas.Select(p => p.Cliente).Distinct().ToList();
        var clientes = await _db.Clientes.AsNoTracking()
            .Where(c => c.Ativo && codigos.Contains(c.Codigo))
            .ToDictionaryAsync(c => c.Codigo, c => c.Id, ct);
        var faltando = codigos.Where(c => !clientes.ContainsKey(c)).ToList();
        if (faltando.Count > 0)
            throw new InvalidOperationException($"Cliente(s) não encontrado(s) ou inativo(s) no banco: {string.Join(", ", faltando)}.");

        var linhas = new List<LinhaAvaliacao>();
        foreach (var p in leitura.Perguntas)
        {
            var texto = p.Pergunta.Trim();
            if (texto.Length > PromptBuilder.MaximoPergunta)
                throw new InvalidOperationException($"linha {p.Linha}: a pergunta passa de {PromptBuilder.MaximoPergunta} caracteres.");

            var relogio = Stopwatch.StartNew();
            var execucao = await ChatService.ExecutarAsync(_candidatos, _ollama, clientes[p.Cliente], p.Cliente, texto, modelo, ct);
            relogio.Stop();
            linhas.Add(Linha(p, execucao, relogio.ElapsedMilliseconds));
        }
        return linhas;
    }

    public static LinhaAvaliacao Linha(PerguntaAvaliacao p, ExecucaoChat e, long tempoMs)
    {
        var ultimaParseavel = e.Tentativas.Select(t => Parse(t.Saida)).LastOrDefault(x => x is not null);
        var tipoObtido = ultimaParseavel?.Tipo ?? string.Empty;
        var ultima = e.Tentativas.LastOrDefault();
        var aprovada = e.Aprovado?.Resposta;

        var falha = e.Tentativas.LastOrDefault(t => t.ErroOllama is not null || t.Validacao is { Valido: false });
        var motivoFalha = falha is null ? string.Empty : falha.ErroOllama is not null ? $"ollama: {falha.ErroOllama}" : falha.Validacao!.Motivo;

        bool? criteriosOk = aprovada is { Tipo: "recomendacao" }
            ? aprovada.Livros.All(id => SatisfazCriterios(e.Selecao.Catalogo.FirstOrDefault(l => l.Id == id), aprovada.Criterios))
            : null;

        return new LinhaAvaliacao(
            p.Cliente, p.Pergunta, p.TipoEsperado, tipoObtido, tipoObtido == p.TipoEsperado,
            Parse(ultima?.Saida) is not null,
            e.Tentativas.FirstOrDefault()?.Validacao?.Valido == true,
            e.Aprovado is not null,
            e.Tentativas.Count,
            motivoFalha,
            aprovada?.Livros.ToList() ?? new List<int>(),
            e.TextoFinal,
            tempoMs,
            p.TipoEsperado == "premissa_inviavel" ? ultimaParseavel is { LivrosVazio: true } : null,
            criteriosOk);
    }

    public static ResumoAvaliacao Resumir(string modelo, IReadOnlyList<LinhaAvaliacao> linhas, DateTime geradoEmUtc) => new(
        modelo,
        geradoEmUtc,
        Metricas(linhas),
        linhas.GroupBy(l => l.TipoEsperado).OrderBy(g => g.Key, StringComparer.Ordinal).ToDictionary(g => g.Key, g => Metricas(g.ToList())));

    public static MetricasAvaliacao Metricas(IReadOnlyList<LinhaAvaliacao> l)
    {
        static double Pct(int parte, int total) => total == 0 ? 0 : Math.Round(100.0 * parte / total, 1);
        static double? PctOpc(IEnumerable<bool?> v)
        {
            var xs = v.Where(x => x.HasValue).Select(x => x!.Value).ToList();
            return xs.Count == 0 ? null : Math.Round(100.0 * xs.Count(x => x) / xs.Count, 1);
        }

        return new MetricasAvaliacao(
            l.Count,
            Pct(l.Count(x => x.JsonValido), l.Count),
            Pct(l.Count(x => x.Valido1aTentativa), l.Count),
            Pct(l.Count(x => x.ValidoFinal), l.Count),
            Pct(l.Count(x => x.ValidoFinal && !x.Valido1aTentativa), l.Count),
            Pct(l.Count(x => x.TipoCorreto), l.Count),
            PctOpc(l.Select(x => x.TipoEsperado == "recomendacao" ? x.ValidoFinal && x.TipoObtido == "recomendacao" : (bool?)null)),
            PctOpc(l.Select(x => x.PremissaLivrosVazio)),
            l.Count == 0 ? 0 : Math.Round(l.Average(x => x.TempoMs), 1),
            PctOpc(l.Select(x => x.CriteriosOk)));
    }

    public static async Task<(string Csv, string Resumo)> GravarAsync(
        string pasta, string modelo, IReadOnlyList<LinhaAvaliacao> linhas, ResumoAvaliacao resumo, CancellationToken ct = default)
    {
        Directory.CreateDirectory(pasta);
        var nome = NomeSeguro(modelo);
        var csv = Path.Combine(pasta, $"avaliacao-{nome}.csv");
        var json = Path.Combine(pasta, $"resumo-{nome}.json");
        await File.WriteAllTextAsync(csv, Csv(linhas), Utf8ComBom, ct);
        await File.WriteAllTextAsync(json, JsonSerializer.Serialize(resumo, JsonResumo), new UTF8Encoding(false), ct);
        return (csv, json);
    }

    public static ResumoAvaliacao LerResumo(string arquivo)
    {
        if (!File.Exists(arquivo)) throw new InvalidOperationException($"Resumo não encontrado: '{arquivo}'.");
        return JsonSerializer.Deserialize<ResumoAvaliacao>(File.ReadAllText(arquivo))
            ?? throw new InvalidOperationException($"Resumo inválido: '{arquivo}'.");
    }

    public static string NomeSeguro(string modelo) =>
        string.Concat(modelo.Select(c => c is ':' or '/' or '\\' || Path.GetInvalidFileNameChars().Contains(c) ? '-' : c));

    public const string CabecalhoCsv =
        "cliente;pergunta;tipo_esperado;tipo_obtido;tipo_correto;json_valido;valido_1a_tentativa;valido_final;tentativas;motivo_falha;livros;texto;tempo_ms";

    public static string Csv(IReadOnlyList<LinhaAvaliacao> linhas)
    {
        static string B(bool b) => b ? "sim" : "nao";
        static string C(string s) => s.IndexOfAny(new[] { ';', '"', '\n', '\r' }) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;

        var sb = new StringBuilder(CabecalhoCsv).Append('\n');
        foreach (var l in linhas)
        {
            sb.Append(string.Join(';', new[]
            {
                C(l.Cliente), C(l.Pergunta), C(l.TipoEsperado), C(l.TipoObtido), B(l.TipoCorreto), B(l.JsonValido),
                B(l.Valido1aTentativa), B(l.ValidoFinal), l.Tentativas.ToString(CultureInfo.InvariantCulture), C(l.MotivoFalha),
                string.Join('|', l.Livros), C(l.Texto), l.TempoMs.ToString(CultureInfo.InvariantCulture)
            })).Append('\n');
        }
        return sb.ToString();
    }

    private sealed record SaidaParseada(string? Tipo, bool LivrosVazio);

    private static SaidaParseada? Parse(string? saida)
    {
        if (string.IsNullOrWhiteSpace(saida)) return null;
        try
        {
            using var doc = JsonDocument.Parse(saida);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return null;
            var r = doc.RootElement;
            var tipo = r.TryGetProperty("tipo", out var t) && t.ValueKind == JsonValueKind.String ? t.GetString() : null;
            var livrosVazio = r.TryGetProperty("livros", out var l) && l.ValueKind == JsonValueKind.Array && l.GetArrayLength() == 0;
            return new SaidaParseada(tipo, livrosVazio);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    // Os mesmos critérios objetivos que a regra R14 confere (categoria, autor, máximo e mínimo de páginas)
    private static bool SatisfazCriterios(LivroResumo? livro, CriteriosPedido c)
    {
        if (livro is null) return false;
        if (c.Categoria is not null && TextoNormalizador.Normalizar(livro.Categoria) != TextoNormalizador.Normalizar(c.Categoria)) return false;
        if (c.Autor is not null && TextoNormalizador.Normalizar(livro.Autor) != TextoNormalizador.Normalizar(c.Autor)) return false;
        if (c.MaxPaginas is int max && livro.NumeroPaginas > max) return false;
        if (c.MinPaginas is int min && livro.NumeroPaginas < min) return false;
        return true;
    }
}

// --comparar: uma coluna por modelo e a diferença entre a primeira e a última
public static class ComparadorAvaliacao
{
    public const string ArquivoComparacao = "comparacao.md";

    private sealed record Metrica(string Nome, Func<MetricasAvaliacao, double?> Valor, string Unidade);

    private static readonly Metrica[] Gerais =
    {
        new("Perguntas", m => m.Total, ""),
        new("JSON válido (%)", m => m.PctJsonValido, "pp"),
        new("Válido na 1ª tentativa (%)", m => m.PctValido1aTentativa, "pp"),
        new("Válido com a nova tentativa (%)", m => m.PctValidoFinal, "pp"),
        new("Recuperado pela nova tentativa (%)", m => m.PctRecuperadoNaNovaTentativa, "pp"),
        new("Tipo correto (%)", m => m.PctTipoCorreto, "pp"),
        new("Recomendação esperada → recomendação válida (%)", m => m.PctRecomendacaoEsperadaOk, "pp"),
        new("premissa_inviavel com livros vazio (%)", m => m.PctPremissaInviavelLivrosVazio, "pp"),
        new("Tempo médio (ms)", m => m.TempoMedioMs, "ms")
    };

    // Fora do destaque: vai no fim da tabela
    private static readonly Metrica Conferencia =
        new("Conferência do guardrail (100% por construção)", m => m.PctConferenciaGuardrail100PorConstrucao, "pp");

    private static readonly Metrica[] PorTipo =
    {
        new("válido com a nova tentativa (%)", m => m.PctValidoFinal, "pp"),
        new("tipo correto (%)", m => m.PctTipoCorreto, "pp"),
        new("recomendação válida (%)", m => m.PctRecomendacaoEsperadaOk, "pp")
    };

    public static string Tabela(IReadOnlyList<ResumoAvaliacao> resumos)
    {
        if (resumos.Count < 2) throw new InvalidOperationException("Informe ao menos dois resumos para comparar.");

        var sb = new StringBuilder();
        sb.Append("| Métrica | ").Append(string.Join(" | ", resumos.Select(r => r.Modelo))).Append(" | Diferença (última − primeira) |\n");
        sb.Append("|---|").Append(string.Concat(resumos.Select(_ => "---|"))).Append("---|\n");

        foreach (var m in Gerais) Linha(sb, m.Nome, resumos.Select(r => m.Valor(r.Geral)).ToList(), m.Unidade);

        var tipos = resumos.SelectMany(r => r.PorTipoEsperado.Keys).Distinct().OrderBy(t => t, StringComparer.Ordinal);
        foreach (var tipo in tipos)
        foreach (var m in PorTipo)
        {
            var valores = resumos.Select(r => r.PorTipoEsperado.TryGetValue(tipo, out var x) ? m.Valor(x) : null).ToList();
            if (valores.All(v => v is null)) continue; // métrica que não se aplica a este tipo
            Linha(sb, $"{tipo}: {m.Nome}", valores, m.Unidade);
        }

        Linha(sb, Conferencia.Nome, resumos.Select(r => Conferencia.Valor(r.Geral)).ToList(), Conferencia.Unidade);
        return sb.ToString();
    }

    public static double? Diferenca(IReadOnlyList<double?> valores) =>
        valores[0] is double a && valores[^1] is double b ? Math.Round(b - a, 1) : null;

    private static void Linha(StringBuilder sb, string nome, IReadOnlyList<double?> valores, string unidade)
    {
        static string F(double? v) => v is double d ? d.ToString("0.#", CultureInfo.GetCultureInfo("pt-BR")) : "–";
        var dif = Diferenca(valores);
        var difTexto = dif is double d ? (d > 0 ? "+" : "") + F(d) + (unidade.Length > 0 ? " " + unidade : "") : "–";
        sb.Append("| ").Append(nome).Append(" | ").Append(string.Join(" | ", valores.Select(F))).Append(" | ").Append(difTexto).Append(" |\n");
    }
}
