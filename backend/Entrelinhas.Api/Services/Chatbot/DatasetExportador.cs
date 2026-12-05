using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Entrelinhas.Api.Services.Chatbot;

// Rastreabilidade do RNF0044: o que entrou em cada versão do modelo. Só identificadores pseudonimizados.
public sealed record ManifestoDataset(
    string VersaoContrato,
    DateTime GeradoEmUtc,
    int Semente,
    int Repeticoes,
    string HashTreino,
    int TotalTreino,
    int TotalAvaliacao,
    int ComprasConsideradas,
    IReadOnlyDictionary<string, int> PorTipo,
    IReadOnlyDictionary<string, int> PorCliente,
    IReadOnlyDictionary<string, int> Descartados,
    int SemCandidatos);

public static class DatasetExportador
{
    public const string ArquivoTreino = "treino.jsonl";
    public const string ArquivoAvaliacao = "avaliacao-apresentacao.jsonl";
    public const string ArquivoManifesto = "manifesto.json";

    private static readonly JsonSerializerOptions JsonLinha = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private static readonly JsonSerializerOptions JsonManifesto = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        WriteIndented = true
    };

    private static readonly UTF8Encoding Utf8SemBom = new(false);

    public static async Task<ManifestoDataset> ExportarAsync(
        ResultadoDataset resultado,
        IReadOnlyList<ClienteTreino> clientes,
        string pasta,
        OpcoesDataset opcoes,
        string segredo,
        DateTime geradoEmUtc,
        CancellationToken ct = default)
    {
        GarantirPastaDeSaidaVazia(pasta);
        Directory.CreateDirectory(pasta);

        var treino = Serializar(resultado.Treino);
        var avaliacao = Serializar(resultado.Avaliacao);
        await File.WriteAllTextAsync(Path.Combine(pasta, ArquivoTreino), treino, Utf8SemBom, ct);
        await File.WriteAllTextAsync(Path.Combine(pasta, ArquivoAvaliacao), avaliacao, Utf8SemBom, ct);

        var todos = resultado.Treino.Concat(resultado.Avaliacao).ToList();
        var manifesto = new ManifestoDataset(
            PromptBuilder.VersaoContrato,
            geradoEmUtc,
            opcoes.Semente,
            opcoes.Repeticoes,
            Convert.ToHexString(SHA256.HashData(Utf8SemBom.GetBytes(treino))).ToLowerInvariant(),
            resultado.Treino.Count,
            resultado.Avaliacao.Count,
            clientes.Sum(c => c.Compras.Count),
            todos.GroupBy(e => e.Tipo).OrderBy(g => g.Key, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Count()),
            todos.GroupBy(e => Pseudonimo(segredo, e.ClienteCodigo)).OrderBy(g => g.Key, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Count()),
            resultado.Descartados.OrderBy(d => d.Key, StringComparer.Ordinal).ToDictionary(d => d.Key, d => d.Value),
            resultado.SemCandidatos);

        await File.WriteAllTextAsync(
            Path.Combine(pasta, ArquivoManifesto),
            JsonSerializer.Serialize(manifesto, JsonManifesto),
            Utf8SemBom,
            ct);

        return manifesto;
    }

    // Identificador estável que não revela o código do cliente (HMAC com segredo do sistema)
    public static string Pseudonimo(string segredo, string codigoCliente)
    {
        var hash = HMACSHA256.HashData(Utf8SemBom.GetBytes(segredo), Utf8SemBom.GetBytes(codigoCliente));
        return Convert.ToHexString(hash)[..12].ToLowerInvariant();
    }

    // Uma linha do treino.jsonl (sem o "\n"). Usada pelo v1 e pelo v2, para as linhas saírem no mesmo formato.
    public static string LinhaTreino(IEnumerable<MensagemPrompt> mensagens) =>
        JsonSerializer.Serialize(new { messages = mensagens.Select(m => new { role = m.Role, content = m.Content }) }, JsonLinha);

    public static string HashSha256(string texto) =>
        Convert.ToHexString(SHA256.HashData(Utf8SemBom.GetBytes(texto))).ToLowerInvariant();

    // Nunca sobrescrever um dataset: a pasta de saída precisa não existir ou estar vazia
    public static void GarantirPastaDeSaidaVazia(string pasta)
    {
        if (Directory.Exists(pasta) && Directory.EnumerateFileSystemEntries(pasta).Any())
            throw new InvalidOperationException(
                $"A pasta de saída '{pasta}' já existe e não está vazia. Escolha outra pasta: um dataset nunca é sobrescrito.");
    }

    private static string Serializar(IEnumerable<ExemploTreino> exemplos)
    {
        var sb = new StringBuilder();
        foreach (var e in exemplos)
        {
            sb.Append(LinhaTreino(e.Mensagens));
            sb.Append('\n');
        }
        return sb.ToString();
    }
}
