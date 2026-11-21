using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Entrelinhas.Api.Services.Chatbot;

// Uma resposta do assistente avaliada pelo cliente, com a pergunta que a originou
public sealed record RegistroFeedback(
    int FeedbackId,
    int MensagemId,
    string ClienteCodigo,
    string? VersaoModelo,
    bool Util,
    string? TipoResposta,
    string? Pergunta,
    string Resposta,
    string? ContextoJson,
    string? SaidaBruta,
    string? ResultadoValidacao);

public sealed record ResumoFeedback(
    DateTime GeradoEmUtc,
    int TotalAvaliacoes,
    int Uteis,
    int NaoUteis,
    int Elegiveis,
    IReadOnlyDictionary<string, int> Exclusoes);

public sealed record ClassificacaoFeedback(
    IReadOnlyList<RegistroFeedback> Elegiveis,
    IReadOnlyList<RegistroFeedback> NaoUteis,
    IReadOnlyDictionary<int, string> MotivoPorFeedback,   // só das úteis excluídas
    IReadOnlyDictionary<string, int> Exclusoes);

// Contrato, seções 6, 7, 8 (item 10) e 9: resposta útil só vira exemplo de treino se passou na validação,
// na proteção de dados e na revisão humana. Aqui sai o arquivo para a revisão (aprovado:false); a decisão
// é do revisor. Não útil fica fora do treino, registrada para análise.
public static class FeedbackExportador
{
    public const string ArquivoRevisao = "feedback-revisao.jsonl";
    public const string ArquivoNaoUtil = "feedback-nao-util.jsonl";
    public const string ArquivoResumo = "feedback-resumo.json";
    public const string ArquivoRevisaoCsv = "feedback-revisao.csv";   // planilha para a revisão humana
    public const string CabecalhoRevisaoCsv = "feedbackId;origem;tipo;pergunta;resposta;aprovado;observacao";
    public const string SemModelo = "sem-modelo";

    // Ordem de verificação: cada útil excluída conta um único motivo, o primeiro que falhar
    public const string MotivoApresentacao = "cliente_apresentacao";
    public const string MotivoSemContexto = "sem_contexto";
    public const string MotivoValidacao = "validacao";
    public const string MotivoDadoPessoal = "dado_pessoal";
    public const string MotivoDuplicata = "duplicata";
    public static readonly IReadOnlyList<string> Motivos = new[]
    {
        MotivoApresentacao, MotivoSemContexto, MotivoValidacao, MotivoDadoPessoal, MotivoDuplicata
    };

    private static readonly HashSet<string> CamposResposta = new() { "tipo", "resposta", "livros", "criterios" };

    private static readonly JsonSerializerOptions JsonLinha = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private static readonly JsonSerializerOptions JsonResumo = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    private static readonly UTF8Encoding Utf8SemBom = new(false);
    private static readonly UTF8Encoding Utf8ComBom = new(true); // a planilha abre direto no Excel

    // Uma linha por elegível, na ordem do feedback-revisao.jsonl. origem = nome da versão do modelo que respondeu,
    // ou "sem-modelo" (VersaoModeloId nulo: dado de teste). resposta = o texto final que o cliente viu.
    // aprovado e observacao saem vazios para o revisor preencher.
    public static string CsvRevisao(IEnumerable<RegistroFeedback> elegiveis)
    {
        var sb = new StringBuilder(CabecalhoRevisaoCsv).Append('\n');
        foreach (var r in elegiveis)
        {
            sb.Append(CsvTexto.Linha(new[]
            {
                r.FeedbackId.ToString(System.Globalization.CultureInfo.InvariantCulture),
                r.VersaoModelo ?? SemModelo, r.TipoResposta, r.Pergunta, r.Resposta, "", ""
            })).Append('\n');
        }
        return sb.ToString();
    }

    public static ClassificacaoFeedback Classificar(IEnumerable<RegistroFeedback> registros, IReadOnlySet<string> clientesDaApresentacao)
    {
        var elegiveis = new List<RegistroFeedback>();
        var naoUteis = new List<RegistroFeedback>();
        var motivos = new Dictionary<int, string>();
        var exclusoes = Motivos.ToDictionary(m => m, _ => 0);
        var promptsVistos = new HashSet<string>();

        foreach (var r in registros.OrderBy(r => r.MensagemId))
        {
            if (!r.Util) { naoUteis.Add(r); continue; }

            var motivo = Motivo(r, clientesDaApresentacao, promptsVistos);
            if (motivo is null) { elegiveis.Add(r); continue; }

            motivos[r.FeedbackId] = motivo;
            exclusoes[motivo]++;
        }

        return new ClassificacaoFeedback(elegiveis, naoUteis, motivos, exclusoes);
    }

    public static async Task<ResumoFeedback> ExportarAsync(
        IReadOnlyList<RegistroFeedback> registros,
        string pasta,
        IReadOnlySet<string> clientesDaApresentacao,
        string segredo,
        DateTime geradoEmUtc,
        CancellationToken ct = default)
    {
        var c = Classificar(registros, clientesDaApresentacao);
        Directory.CreateDirectory(pasta);

        var revisao = new StringBuilder();
        foreach (var r in c.Elegiveis)
        {
            revisao.Append(JsonSerializer.Serialize(new
            {
                feedbackId = r.FeedbackId,
                mensagemId = r.MensagemId,
                clientePseudonimo = DatasetExportador.Pseudonimo(segredo, r.ClienteCodigo),
                versaoModelo = r.VersaoModelo ?? SemModelo,
                tipo = r.TipoResposta,
                pergunta = r.Pergunta,
                resposta = r.Resposta,
                messages = MensagensDeTreino(r)!,
                aprovado = false,
                revisor = "",
                observacao = ""
            }, JsonLinha)).Append('\n');
        }

        var naoUtil = new StringBuilder();
        foreach (var r in c.NaoUteis)
        {
            naoUtil.Append(JsonSerializer.Serialize(new
            {
                feedbackId = r.FeedbackId,
                mensagemId = r.MensagemId,
                clientePseudonimo = DatasetExportador.Pseudonimo(segredo, r.ClienteCodigo),
                versaoModelo = r.VersaoModelo ?? SemModelo,
                tipo = r.TipoResposta,
                pergunta = r.Pergunta,
                resposta = r.Resposta,
                messages = MensagensDeTreino(r)
            }, JsonLinha)).Append('\n');
        }

        var resumo = new ResumoFeedback(
            geradoEmUtc,
            registros.Count,
            registros.Count(r => r.Util),
            c.NaoUteis.Count,
            c.Elegiveis.Count,
            c.Exclusoes);

        await File.WriteAllTextAsync(Path.Combine(pasta, ArquivoRevisao), revisao.ToString(), Utf8SemBom, ct);
        await File.WriteAllTextAsync(Path.Combine(pasta, ArquivoRevisaoCsv), CsvRevisao(c.Elegiveis), Utf8ComBom, ct);
        await File.WriteAllTextAsync(Path.Combine(pasta, ArquivoNaoUtil), naoUtil.ToString(), Utf8SemBom, ct);
        await File.WriteAllTextAsync(Path.Combine(pasta, ArquivoResumo), JsonSerializer.Serialize(resumo, JsonResumo), Utf8SemBom, ct);
        return resumo;
    }

    // [system, user] do ContextoJson (o prompt exato) + assistant = SaidaBruta exata; null se faltar algo
    public static IReadOnlyList<object>? MensagensDeTreino(RegistroFeedback r)
    {
        var prompt = LerPrompt(r.ContextoJson);
        if (prompt is null || string.IsNullOrWhiteSpace(r.SaidaBruta)) return null;
        return new object[]
        {
            new { role = "system", content = prompt.Value.Sistema },
            new { role = "user", content = prompt.Value.Usuario },
            new { role = "assistant", content = r.SaidaBruta }
        };
    }

    public static bool TemDadoPessoal(string? texto) =>
        !string.IsNullOrEmpty(texto) &&
        (texto.Contains(MascaradorDados.Marcacao, StringComparison.Ordinal) || MascaradorDados.Mascarar(texto).Ocorrencias > 0);

    private static string? Motivo(RegistroFeedback r, IReadOnlySet<string> apresentacao, HashSet<string> promptsVistos)
    {
        if (apresentacao.Contains(r.ClienteCodigo)) return MotivoApresentacao;

        var prompt = LerPrompt(r.ContextoJson);
        if (prompt is null || !SaidaValida(r.SaidaBruta, r.TipoResposta)) return MotivoSemContexto;

        // A validação foi feita na hora, com o contexto exato e o catálogo daquele momento
        if (r.ResultadoValidacao != "ok") return MotivoValidacao;

        // Duas camadas (Q1): o chat mascara na entrada; aqui sai o que ainda tenha a marca ou dado cru
        if (TemDadoPessoal(r.Pergunta) || TemDadoPessoal(r.Resposta)) return MotivoDadoPessoal;

        // Mesmo prompt exato = mesma entrada de treino (Q2); fica o primeiro
        if (!promptsVistos.Add(prompt.Value.Usuario)) return MotivoDuplicata;

        return null;
    }

    private static (string Sistema, string Usuario)? LerPrompt(string? contextoJson)
    {
        if (string.IsNullOrWhiteSpace(contextoJson)) return null;
        try
        {
            using var doc = JsonDocument.Parse(contextoJson);
            if (doc.RootElement.ValueKind != JsonValueKind.Array || doc.RootElement.GetArrayLength() != 2) return null;
            var sistema = doc.RootElement[0];
            var usuario = doc.RootElement[1];
            if (Texto(sistema, "role") != "system" || Texto(usuario, "role") != "user") return null;
            var s = Texto(sistema, "content");
            var u = Texto(usuario, "content");
            return string.IsNullOrEmpty(s) || string.IsNullOrEmpty(u) ? null : (s, u);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static bool SaidaValida(string? saida, string? tipoGravado)
    {
        if (string.IsNullOrWhiteSpace(saida)) return false;
        try
        {
            using var doc = JsonDocument.Parse(saida);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return false;
            var nomes = doc.RootElement.EnumerateObject().Select(p => p.Name).ToList();
            return nomes.Count == CamposResposta.Count && CamposResposta.SetEquals(nomes)
                && Texto(doc.RootElement, "tipo") == tipoGravado;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static string? Texto(JsonElement el, string propriedade) =>
        el.ValueKind == JsonValueKind.Object && el.TryGetProperty(propriedade, out var p) && p.ValueKind == JsonValueKind.String
            ? p.GetString()
            : null;
}
