using System.Text;
using System.Text.Json;

namespace Entrelinhas.Api.Services.Chatbot;

public sealed record PerguntaAvaliacao(int Linha, string Cliente, string Pergunta, string TipoEsperado);

public sealed record LeituraAvaliacao(IReadOnlyList<PerguntaAvaliacao> Perguntas, IReadOnlyList<string> Erros)
{
    public bool Valida => Erros.Count == 0;
}

public sealed record Coincidencia(string Tipo, string PerguntaManual, string PerguntaDataset, string Origem, double Similaridade);

// Arquivo de avaliação manual (C:\ia\avaliacao-manual.csv): perguntas dos clientes da apresentação que NUNCA
// podem aparecer no treino. Limitação declarada: a verificação é por texto (igualdade normalizada e
// sobreposição de palavras); não detecta paráfrases de significado.
public static class AvaliacaoManual
{
    public const string Cabecalho = "cliente;pergunta;tipo_esperado";
    public const string Igual = "IGUAL";
    public const string Parecida = "PARECIDA";
    public const double LimiteParecida = 0.8;

    private static readonly UTF8Encoding Utf8SemBom = new(false);

    public static LeituraAvaliacao Ler(string arquivo)
    {
        if (!File.Exists(arquivo))
            throw new InvalidOperationException($"Arquivo de avaliação manual não encontrado: '{arquivo}'.");
        return Interpretar(File.ReadAllText(arquivo, Utf8SemBom));
    }

    public static LeituraAvaliacao Interpretar(string texto)
    {
        var perguntas = new List<PerguntaAvaliacao>();
        var erros = new List<string>();
        var linhas = texto.TrimStart('\uFEFF').Split('\n').Select(l => l.TrimEnd('\r')).ToList();

        if (linhas.Count == 0 || linhas[0].Trim() != Cabecalho)
        {
            erros.Add($"linha 1: o cabeçalho deve ser exatamente \"{Cabecalho}\".");
            return new LeituraAvaliacao(perguntas, erros);
        }

        for (var i = 1; i < linhas.Count; i++)
        {
            if (string.IsNullOrWhiteSpace(linhas[i])) continue;
            var n = i + 1;
            var campos = linhas[i].Split(';');
            if (campos.Length != 3) { erros.Add($"linha {n}: são esperadas 3 colunas separadas por \";\" e vieram {campos.Length}."); continue; }

            var (cliente, pergunta, tipo) = (campos[0].Trim(), campos[1].Trim(), campos[2].Trim());
            if (!ChatbotSeedDados.ClientesDaApresentacao.Contains(cliente))
                erros.Add($"linha {n}: o cliente deve ser {string.Join(" ou ", ChatbotSeedDados.ClientesDaApresentacao)}, e veio \"{cliente}\".");
            if (pergunta.Length == 0)
                erros.Add($"linha {n}: a pergunta está vazia.");
            if (!RespostaValidator.Tipos.Contains(tipo))
                erros.Add($"linha {n}: tipo_esperado \"{tipo}\" inválido (use {string.Join(", ", RespostaValidator.Tipos)}).");

            perguntas.Add(new PerguntaAvaliacao(n, cliente, pergunta, tipo));
        }

        if (perguntas.Count == 0 && erros.Count == 0) erros.Add("o arquivo não tem nenhuma pergunta.");
        return new LeituraAvaliacao(erros.Count == 0 ? perguntas : Array.Empty<PerguntaAvaliacao>(), erros);
    }

    // Perguntas do arquivo, normalizadas (para a exclusão do feedback no dataset v2); recusa CSV inválido
    public static IReadOnlySet<string> PerguntasNormalizadas(string arquivo)
    {
        var leitura = Ler(arquivo);
        if (!leitura.Valida)
            throw new InvalidOperationException("Arquivo de avaliação manual inválido: " + string.Join(" ", leitura.Erros));
        return leitura.Perguntas.Select(p => TextoNormalizador.Normalizar(p.Pergunta)).ToHashSet();
    }

    // "Pergunta: ..." do prompt do usuário de cada linha de um .jsonl de treino/avaliação
    public static IEnumerable<string> PerguntasDoJsonl(string arquivo)
    {
        foreach (var linha in File.ReadLines(arquivo, Utf8SemBom))
        {
            if (linha.Length == 0) continue;
            using var doc = JsonDocument.Parse(linha);
            var usuario = doc.RootElement.GetProperty("messages")[1].GetProperty("content").GetString() ?? string.Empty;
            var pergunta = usuario.Split('\n').LastOrDefault(l => l.StartsWith("Pergunta: ", StringComparison.Ordinal));
            if (pergunta is not null) yield return pergunta["Pergunta: ".Length..];
        }
    }

    // IGUAL: texto normalizado igual; PARECIDA: Jaccard das palavras >= 0,8. Uma ocorrência por par e origem.
    public static IReadOnlyList<Coincidencia> Verificar(
        IReadOnlyList<PerguntaAvaliacao> manuais, IEnumerable<(string Origem, string Pergunta)> doDataset)
    {
        var distintas = doDataset
            .GroupBy(d => (d.Origem, Normalizada: TextoNormalizador.Normalizar(d.Pergunta)))
            .Select(g => (g.Key.Origem, g.Key.Normalizada, Original: g.First().Pergunta))
            .ToList();

        var resultado = new List<Coincidencia>();
        foreach (var m in manuais)
        {
            var nm = TextoNormalizador.Normalizar(m.Pergunta);
            foreach (var d in distintas)
            {
                if (nm == d.Normalizada) { resultado.Add(new Coincidencia(Igual, m.Pergunta, d.Original, d.Origem, 1)); continue; }
                var j = Jaccard(nm, d.Normalizada);
                if (j >= LimiteParecida) resultado.Add(new Coincidencia(Parecida, m.Pergunta, d.Original, d.Origem, j));
            }
        }
        return resultado;
    }

    public static double Jaccard(string a, string b)
    {
        var pa = TextoNormalizador.Normalizar(a).Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
        var pb = TextoNormalizador.Normalizar(b).Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
        if (pa.Count == 0 && pb.Count == 0) return 1;
        return pa.Intersect(pb).Count() / (double)pa.Union(pb).Count();
    }
}
