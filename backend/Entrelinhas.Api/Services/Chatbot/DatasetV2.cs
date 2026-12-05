using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Entrelinhas.Api.Services.Chatbot;

// Dataset anterior, lido e conferido (o v2 nunca escreve nele)
public sealed record DatasetAnterior(
    string Pasta,
    string TreinoTexto,                 // bytes exatos do treino.jsonl (UTF-8)
    IReadOnlyList<string> LinhasTreino,
    string AvaliacaoTexto,              // copiada sem alteração
    DateTime GeradoEmUtc,
    int Semente,
    int Repeticoes,
    string HashTreino,
    int TotalTreino);

// Uma linha de feedback-revisao.jsonl (Passo 9), depois da revisão humana
public sealed record FeedbackRevisado(
    int? FeedbackId,
    string? ClientePseudonimo,
    bool? Aprovado,
    string? Revisor,
    string? Pergunta,
    string? Resposta,
    IReadOnlyList<MensagemPrompt>? Mensagens);

public sealed record AnteriorManifesto(string HashTreino, int TotalTreino);

public sealed record NovosPorOrigem(int RegeneradosDoBanco, int GenerosInexistentes, int PaginasDificeis, int ExploracaoCatalogo,
    int CriteriosNaoSuportados, int Feedback);

// Exemplos difíceis de páginas descartados: sem_resultados que diria "nada atende" havendo livro que atende
public sealed record DescartadosPaginasDificeis(int SemResultadosFalso);

public sealed record FeedbackNoManifesto(
    int Revisados,
    int Aprovados,
    int NaoAprovados,
    int AprovadosSemRevisor,
    int ExcluidosNaSegundaCamada,
    IReadOnlyDictionary<string, int> ExclusoesSegundaCamada,
    int ExcluidosPorAvaliacaoManual,   // pergunta igual (normalizada) a uma do arquivo de avaliação manual
    IReadOnlyList<int> Incluidos);

public sealed record ManifestoDatasetV2(
    string VersaoContrato,
    string Versao,
    DateTime GeradoEmUtc,
    int Semente,
    int Repeticoes,
    string HashTreino,
    int TotalTreino,
    int TotalAvaliacao,
    AnteriorManifesto Anterior,
    int ExemplosHerdados,
    int ExemplosNovos,
    NovosPorOrigem NovosPorOrigem,
    int ComprasConsideradas,
    int ComprasNovas,
    DateTime VendidosCongeladosEm,
    FeedbackNoManifesto Feedback,
    IReadOnlyDictionary<string, int> PorTipo,
    IReadOnlyDictionary<string, int> PorCliente,
    IReadOnlyDictionary<string, int> Descartados,
    int SemCandidatos,
    DescartadosPaginasDificeis DescartadosPaginasDificeis,
    IReadOnlyList<string> Limitacoes);

public sealed record ResultadoDatasetV2(string TreinoTexto, string AvaliacaoTexto, ManifestoDatasetV2 Manifesto);

// Contrato v2.1, seções 8 e 9: dataset CUMULATIVO. Ordem do treino: 1) todas as linhas do anterior, sem
// alteração; 2) regenerados do banco (vendas e perfil) que ainda não estavam lá; 3) gêneros inexistentes;
// 4) páginas difíceis; 5) exploração do catálogo; 6) critérios não suportados; 7) feedback aprovado na revisão humana.
// Sem duplicatas (chave = SHA-256 da linha).
public static class DatasetV2
{
    public const string Versao = "v2";
    public const string ExclusaoDadoPessoal = "dado_pessoal";
    public const string ExclusaoEstrutura = "estrutura";
    public const string ExclusaoApresentacao = "cliente_apresentacao";
    public const string ExclusaoDuplicata = "duplicata";

    private static readonly UTF8Encoding Utf8SemBom = new(false);
    private static readonly HashSet<string> CamposResposta = new() { "tipo", "resposta", "livros", "criterios" };

    private static readonly JsonSerializerOptions JsonManifesto = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        WriteIndented = true
    };

    public static readonly IReadOnlyList<string> Limitacoes = new[]
    {
        "A popularidade (vendidos) é congelada na data do dataset anterior, para os pontos antigos se regenerarem idênticos.",
        "Um ponto antigo regenerado diferente (por exemplo, por mudança de preferências do cliente) entra como novo, na origem RegeneradosDoBanco.",
        "Gêneros reservados à avaliação manual (aventura, humor, economia, saúde) não entram no treino."
    };

    // ---------------- Leitura e conferência ----------------

    public static DatasetAnterior LerAnterior(string pasta)
    {
        var arquivoTreino = Path.Combine(pasta, DatasetExportador.ArquivoTreino);
        var arquivoAvaliacao = Path.Combine(pasta, DatasetExportador.ArquivoAvaliacao);
        var arquivoManifesto = Path.Combine(pasta, DatasetExportador.ArquivoManifesto);
        foreach (var a in new[] { arquivoTreino, arquivoAvaliacao, arquivoManifesto })
            if (!File.Exists(a)) throw new InvalidOperationException($"Dataset anterior incompleto: falta '{a}'.");

        var treino = File.ReadAllText(arquivoTreino, Utf8SemBom);
        var avaliacao = File.ReadAllText(arquivoAvaliacao, Utf8SemBom);

        using var doc = JsonDocument.Parse(File.ReadAllText(arquivoManifesto, Utf8SemBom));
        var m = doc.RootElement;
        var hash = m.GetProperty("HashTreino").GetString() ?? string.Empty;
        var total = m.GetProperty("TotalTreino").GetInt32();

        // Integridade: o arquivo é exatamente o que o manifesto descreve
        if (DatasetExportador.HashSha256(treino) != hash)
            throw new InvalidOperationException("O treino.jsonl anterior não confere com o HashTreino do manifesto anterior. Nada foi gerado.");

        var linhas = Linhas(treino);
        if (linhas.Count != total)
            throw new InvalidOperationException($"O treino.jsonl anterior tem {linhas.Count} linhas, mas o manifesto diz {total}. Nada foi gerado.");

        return new DatasetAnterior(
            pasta, treino, linhas, avaliacao,
            m.GetProperty("GeradoEmUtc").GetDateTime().ToUniversalTime(),
            m.GetProperty("Semente").GetInt32(),
            m.GetProperty("Repeticoes").GetInt32(),
            hash, total);
    }

    public static IReadOnlyList<FeedbackRevisado> LerFeedback(string arquivo)
    {
        if (!File.Exists(arquivo)) throw new InvalidOperationException($"Arquivo de feedback revisado não encontrado: '{arquivo}'.");
        return Linhas(File.ReadAllText(arquivo, Utf8SemBom)).Select(LerLinhaFeedback).ToList();
    }

    public static FeedbackRevisado LerLinhaFeedback(string linha)
    {
        try
        {
            using var doc = JsonDocument.Parse(linha);
            var r = doc.RootElement;
            IReadOnlyList<MensagemPrompt>? mensagens = null;
            if (r.TryGetProperty("messages", out var ms) && ms.ValueKind == JsonValueKind.Array)
            {
                mensagens = ms.EnumerateArray()
                    .Select(x => new MensagemPrompt(Texto(x, "role") ?? string.Empty, Texto(x, "content") ?? string.Empty))
                    .ToList();
            }
            return new FeedbackRevisado(
                r.TryGetProperty("feedbackId", out var id) && id.TryGetInt32(out var i) ? i : null,
                Texto(r, "clientePseudonimo"),
                r.TryGetProperty("aprovado", out var a) && a.ValueKind is JsonValueKind.True or JsonValueKind.False ? a.GetBoolean() : null,
                Texto(r, "revisor"),
                Texto(r, "pergunta"),
                Texto(r, "resposta"),
                mensagens);
        }
        catch (JsonException)
        {
            return new FeedbackRevisado(null, null, null, null, null, null, null);
        }
    }

    // ---------------- Combinação (pura) ----------------

    public static ResultadoDatasetV2 Combinar(
        DatasetAnterior anterior,
        OpcoesDataset opcoes,
        ResultadoDataset regenerados,
        IReadOnlyList<ExemploTreino> generos,
        IReadOnlyList<FeedbackRevisado> feedback,
        string segredo,
        int comprasConsideradas,
        int comprasNovas,
        DateTime geradoEmUtc,
        IReadOnlyList<ExemploTreino>? paginasDificeis = null,
        IReadOnlySet<string>? perguntasAvaliacaoManual = null,   // já normalizadas (AvaliacaoManual.PerguntasNormalizadas)
        int paginasSemResultadosFalso = 0,                        // ResultadoPaginasDificeis.SemResultadosFalso
        IReadOnlyList<ExemploTreino>? exploracaoCatalogo = null,
        IReadOnlyList<ExemploTreino>? criteriosNaoSuportados = null)
    {
        if (opcoes.Semente != anterior.Semente || opcoes.Repeticoes != anterior.Repeticoes)
            throw new InvalidOperationException(
                $"Semente/repetições ({opcoes.Semente}/{opcoes.Repeticoes}) diferentes das do dataset anterior ({anterior.Semente}/{anterior.Repeticoes}).");

        var vistos = anterior.LinhasTreino.Select(DatasetExportador.HashSha256).ToHashSet();
        var treino = new StringBuilder(anterior.TreinoTexto);

        int Acrescentar(IEnumerable<string> linhas)
        {
            var n = 0;
            foreach (var linha in linhas)
            {
                if (!vistos.Add(DatasetExportador.HashSha256(linha))) continue;
                treino.Append(linha).Append('\n');
                n++;
            }
            return n;
        }

        var nRegenerados = Acrescentar(regenerados.Treino.Select(e => DatasetExportador.LinhaTreino(e.Mensagens)));
        var nGeneros = Acrescentar(generos.Select(e => DatasetExportador.LinhaTreino(e.Mensagens)));
        var nPaginas = Acrescentar((paginasDificeis ?? Array.Empty<ExemploTreino>()).Select(e => DatasetExportador.LinhaTreino(e.Mensagens)));
        var nExploracao = Acrescentar((exploracaoCatalogo ?? Array.Empty<ExemploTreino>()).Select(e => DatasetExportador.LinhaTreino(e.Mensagens)));
        var nCriterios = Acrescentar((criteriosNaoSuportados ?? Array.Empty<ExemploTreino>()).Select(e => DatasetExportador.LinhaTreino(e.Mensagens)));

        // Feedback: revisão humana + segunda camada
        var pseudonimosApresentacao = ChatbotSeedDados.ClientesDaApresentacao
            .Select(c => DatasetExportador.Pseudonimo(segredo, c)).ToHashSet();
        var exclusoes = new[] { ExclusaoDadoPessoal, ExclusaoEstrutura, ExclusaoApresentacao, ExclusaoDuplicata }.ToDictionary(x => x, _ => 0);
        var incluidos = new List<int>();
        var aprovados = 0;
        var semRevisor = 0;
        var excluidosAvaliacao = 0;
        foreach (var f in feedback)
        {
            if (f.Aprovado != true) continue;
            if (string.IsNullOrWhiteSpace(f.Revisor)) { semRevisor++; continue; }
            aprovados++;

            // Perguntas reservadas para a avaliação manual nunca entram no treino
            if (perguntasAvaliacaoManual is not null && PerguntaReservada(f, perguntasAvaliacaoManual))
            {
                excluidosAvaliacao++;
                continue;
            }

            var motivo = MotivoExclusaoFeedback(f, pseudonimosApresentacao);
            if (motivo is null)
            {
                var linha = DatasetExportador.LinhaTreino(f.Mensagens!);
                if (vistos.Add(DatasetExportador.HashSha256(linha)))
                {
                    treino.Append(linha).Append('\n');
                    if (f.FeedbackId is int id) incluidos.Add(id);
                    continue;
                }
                motivo = ExclusaoDuplicata;
            }
            exclusoes[motivo]++;
        }

        var treinoTexto = treino.ToString();
        var linhasTreino = Linhas(treinoTexto);
        var linhasAvaliacao = Linhas(anterior.AvaliacaoTexto);
        var todas = linhasTreino.Concat(linhasAvaliacao).Select(DescreverLinha).ToList();
        var novos = nRegenerados + nGeneros + nPaginas + nExploracao + nCriterios + incluidos.Count;

        var manifesto = new ManifestoDatasetV2(
            PromptBuilder.VersaoContrato,
            Versao,
            geradoEmUtc,
            opcoes.Semente,
            opcoes.Repeticoes,
            DatasetExportador.HashSha256(treinoTexto),
            linhasTreino.Count,
            linhasAvaliacao.Count,
            new AnteriorManifesto(anterior.HashTreino, anterior.TotalTreino),
            anterior.TotalTreino,
            novos,
            new NovosPorOrigem(nRegenerados, nGeneros, nPaginas, nExploracao, nCriterios, incluidos.Count),
            comprasConsideradas,
            comprasNovas,
            anterior.GeradoEmUtc,
            new FeedbackNoManifesto(
                feedback.Count, aprovados, feedback.Count - aprovados, semRevisor,
                exclusoes.Values.Sum(), exclusoes, excluidosAvaliacao, incluidos),
            todas.GroupBy(d => d.Tipo).OrderBy(g => g.Key, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Count()),
            todas.GroupBy(d => DatasetExportador.Pseudonimo(segredo, d.Cliente)).OrderBy(g => g.Key, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Count()),
            regenerados.Descartados.OrderBy(d => d.Key, StringComparer.Ordinal).ToDictionary(d => d.Key, d => d.Value),
            regenerados.SemCandidatos,
            new DescartadosPaginasDificeis(paginasSemResultadosFalso),
            Limitacoes);

        return new ResultadoDatasetV2(treinoTexto, anterior.AvaliacaoTexto, manifesto);
    }

    public static async Task<ManifestoDatasetV2> GravarAsync(string pasta, DatasetAnterior anterior, ResultadoDatasetV2 r, CancellationToken ct = default)
    {
        GarantirPastaDiferenteDaAnterior(pasta, anterior.Pasta);
        DatasetExportador.GarantirPastaDeSaidaVazia(pasta);
        Directory.CreateDirectory(pasta);

        await File.WriteAllTextAsync(Path.Combine(pasta, DatasetExportador.ArquivoTreino), r.TreinoTexto, Utf8SemBom, ct);
        await File.WriteAllTextAsync(Path.Combine(pasta, DatasetExportador.ArquivoAvaliacao), r.AvaliacaoTexto, Utf8SemBom, ct);
        await File.WriteAllTextAsync(Path.Combine(pasta, DatasetExportador.ArquivoManifesto),
            JsonSerializer.Serialize(r.Manifesto, JsonManifesto), Utf8SemBom, ct);
        return r.Manifesto;
    }

    public static void GarantirPastaDiferenteDaAnterior(string pasta, string anterior)
    {
        static string Normalizar(string p) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(p));
        if (string.Equals(Normalizar(pasta), Normalizar(anterior), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("A pasta de saída é a mesma do dataset anterior. O dataset anterior nunca é alterado.");
    }

    // ---------------- Apoio ----------------

    // A pergunta do feedback (campo "pergunta" ou a linha "Pergunta:" do prompt) é uma das reservadas?
    private static bool PerguntaReservada(FeedbackRevisado f, IReadOnlySet<string> reservadas)
    {
        if (f.Pergunta is not null && reservadas.Contains(TextoNormalizador.Normalizar(f.Pergunta))) return true;
        var usuario = f.Mensagens?.FirstOrDefault(m => m.Role == "user")?.Content;
        return usuario is not null && reservadas.Contains(TextoNormalizador.Normalizar(PerguntaDoPrompt(usuario)));
    }

    // Segunda camada para o feedback aprovado: estrutura, dado pessoal e clientes da apresentação
    private static string? MotivoExclusaoFeedback(FeedbackRevisado f, IReadOnlySet<string> pseudonimosApresentacao)
    {
        var m = f.Mensagens;
        if (m is null || m.Count != 3 || m[0].Role != "system" || m[1].Role != "user" || m[2].Role != "assistant"
            || string.IsNullOrWhiteSpace(m[0].Content) || string.IsNullOrWhiteSpace(m[1].Content) || !RespostaComQuatroChaves(m[2].Content))
            return ExclusaoEstrutura;

        var cliente = ClienteDoPrompt(m[1].Content);
        if ((f.ClientePseudonimo is not null && pseudonimosApresentacao.Contains(f.ClientePseudonimo))
            || ChatbotSeedDados.ClientesDaApresentacao.Contains(cliente))
            return ExclusaoApresentacao;

        if (FeedbackExportador.TemDadoPessoal(f.Pergunta) || FeedbackExportador.TemDadoPessoal(f.Resposta)
            || FeedbackExportador.TemDadoPessoal(PerguntaDoPrompt(m[1].Content)) || FeedbackExportador.TemDadoPessoal(m[2].Content))
            return ExclusaoDadoPessoal;

        return null;
    }

    private static bool RespostaComQuatroChaves(string conteudo)
    {
        try
        {
            using var doc = JsonDocument.Parse(conteudo);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return false;
            var nomes = doc.RootElement.EnumerateObject().Select(p => p.Name).ToList();
            return nomes.Count == CamposResposta.Count && CamposResposta.SetEquals(nomes);
        }
        catch (JsonException)
        {
            return false;
        }
    }

    // "Cliente: S003" é a primeira linha do prompt (PromptBuilder)
    private static string ClienteDoPrompt(string usuario)
    {
        var primeira = usuario.Split('\n')[0];
        return primeira.StartsWith("Cliente: ", StringComparison.Ordinal) ? primeira["Cliente: ".Length..].Trim() : string.Empty;
    }

    private static string PerguntaDoPrompt(string usuario)
    {
        var linha = usuario.Split('\n').LastOrDefault(l => l.StartsWith("Pergunta: ", StringComparison.Ordinal));
        return linha is null ? string.Empty : linha["Pergunta: ".Length..];
    }

    private sealed record DescricaoLinha(string Tipo, string Cliente);

    // Tipo (do JSON do assistant) e cliente (da 1ª linha do prompt) de uma linha do treino
    private static DescricaoLinha DescreverLinha(string linha)
    {
        using var doc = JsonDocument.Parse(linha);
        var mensagens = doc.RootElement.GetProperty("messages");
        var usuario = mensagens[1].GetProperty("content").GetString() ?? string.Empty;
        var assistente = mensagens[2].GetProperty("content").GetString() ?? "{}";
        using var resposta = JsonDocument.Parse(assistente);
        return new DescricaoLinha(Texto(resposta.RootElement, "tipo") ?? "desconhecido", ClienteDoPrompt(usuario));
    }

    private static List<string> Linhas(string texto) =>
        texto.Split('\n').Where(l => l.Length > 0).ToList();

    private static string? Texto(JsonElement el, string propriedade) =>
        el.ValueKind == JsonValueKind.Object && el.TryGetProperty(propriedade, out var p) && p.ValueKind == JsonValueKind.String
            ? p.GetString()
            : null;
}
