using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Entrelinhas.Api.Services.Chatbot;

public sealed record ResultadoRevisao(string Arquivo, int Linhas, int Aprovadas, int NaoAprovadas, int SemDecisao, int ForaDoCsv);

// --aplicar-revisao: leva as decisões da planilha (feedback-revisao.csv) para o jsonl de revisão, gravando um
// arquivo NOVO (feedback-revisado.jsonl). O original nunca é alterado, e nenhuma linha ou campo se perde.
public static class RevisaoFeedback
{
    public const string ArquivoRevisado = "feedback-revisado.jsonl";

    private static readonly UTF8Encoding Utf8SemBom = new(false);
    private static readonly JsonSerializerOptions JsonLinha = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private enum Decisao { Aprovado, NaoAprovado, SemDecisao }

    public static async Task<ResultadoRevisao> AplicarAsync(string arquivoCsv, string arquivoJsonl, string revisor, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(revisor)) throw new InvalidOperationException("Informe o revisor com --revisor <nome>.");
        if (!File.Exists(arquivoCsv)) throw new InvalidOperationException($"Planilha de revisão não encontrada: '{arquivoCsv}'.");
        if (!File.Exists(arquivoJsonl)) throw new InvalidOperationException($"Arquivo jsonl não encontrado: '{arquivoJsonl}'.");

        var destino = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(arquivoJsonl))!, ArquivoRevisado);
        if (string.Equals(Path.GetFullPath(destino), Path.GetFullPath(arquivoJsonl), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("O jsonl de entrada já se chama feedback-revisado.jsonl; o original nunca é sobrescrito.");
        if (File.Exists(destino))
            throw new InvalidOperationException($"'{destino}' já existe. Apague ou renomeie antes de aplicar de novo (nada foi sobrescrito).");

        var texto = Aplicar(
            await File.ReadAllTextAsync(arquivoCsv, Utf8SemBom, ct),
            await File.ReadAllTextAsync(arquivoJsonl, Utf8SemBom, ct),
            revisor.Trim(),
            out var resultado);

        await File.WriteAllTextAsync(destino, texto, Utf8SemBom, ct);
        return resultado with { Arquivo = destino };
    }

    // Função pura: devolve o novo jsonl. Recusa (com a lista de problemas) se a planilha tiver algo inválido.
    public static string Aplicar(string csv, string jsonl, string revisor, out ResultadoRevisao resultado)
    {
        var problemas = new List<string>();
        var registros = CsvTexto.Ler(csv);
        if (registros.Count == 0 || string.Join(CsvTexto.Separador, registros[0].Campos) != FeedbackExportador.CabecalhoRevisaoCsv)
            throw new InvalidOperationException($"Planilha inválida: o cabeçalho deve ser \"{FeedbackExportador.CabecalhoRevisaoCsv}\".");

        // Linhas do jsonl, na ordem, com todos os campos
        var linhasJsonl = jsonl.Split('\n').Select(l => l.TrimEnd('\r')).Where(l => l.Length > 0).ToList();
        var nos = new List<JsonObject>();
        var porId = new Dictionary<int, JsonObject>();
        foreach (var (linha, i) in linhasJsonl.Select((l, i) => (l, i)))
        {
            if (JsonNode.Parse(linha) is not JsonObject o || o["feedbackId"] is not JsonValue v || !v.TryGetValue<int>(out var id))
                throw new InvalidOperationException($"jsonl inválido: a linha {i + 1} não tem feedbackId.");
            nos.Add(o);
            porId[id] = o;
        }

        var decisoes = new Dictionary<int, (Decisao Decisao, string Observacao)>();
        foreach (var (linha, campos) in registros.Skip(1))
        {
            if (campos.Count != 7) { problemas.Add($"linha {linha}: são esperadas 7 colunas e vieram {campos.Count}."); continue; }
            if (!int.TryParse(campos[0].Trim(), out var id)) { problemas.Add($"linha {linha}: feedbackId \"{campos[0]}\" não é um número."); continue; }
            if (decisoes.ContainsKey(id)) { problemas.Add($"linha {linha}: feedbackId {id} repetido."); continue; }
            if (!porId.ContainsKey(id)) { problemas.Add($"linha {linha}: feedbackId {id} não existe no jsonl."); continue; }

            var valor = TextoNormalizador.Normalizar(campos[5]);
            Decisao? decisao = valor switch { "sim" => Decisao.Aprovado, "nao" => Decisao.NaoAprovado, "" => Decisao.SemDecisao, _ => null };
            if (decisao is null) { problemas.Add($"linha {linha}: aprovado \"{campos[5]}\" inválido (use sim, nao ou deixe vazio)."); continue; }

            decisoes[id] = (decisao.Value, campos[6]);
        }

        if (problemas.Count > 0)
            throw new InvalidOperationException("Planilha recusada, nada foi gravado:\n" + string.Join("\n", problemas));

        foreach (var (id, (decisao, observacao)) in decisoes)
        {
            var o = porId[id];
            o["aprovado"] = decisao == Decisao.Aprovado;
            if (decisao == Decisao.Aprovado) o["revisor"] = revisor;
            if (observacao.Length > 0) o["observacao"] = observacao;
        }

        resultado = new ResultadoRevisao(
            string.Empty,
            decisoes.Count,
            decisoes.Values.Count(d => d.Decisao == Decisao.Aprovado),
            decisoes.Values.Count(d => d.Decisao == Decisao.NaoAprovado),
            decisoes.Values.Count(d => d.Decisao == Decisao.SemDecisao),
            nos.Count - decisoes.Count);

        var sb = new StringBuilder();
        foreach (var o in nos) sb.Append(o.ToJsonString(JsonLinha)).Append('\n');
        return sb.ToString();
    }
}
