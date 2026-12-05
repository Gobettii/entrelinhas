using System.Globalization;
using System.Text;
using Entrelinhas.Api.Models;

namespace Entrelinhas.Api.Services.Chatbot;

public sealed record MensagemPrompt(string Role, string Content);

// Tudo o que entra no prompt. Note que só existe o CÓDIGO do cliente:
// nome, CPF, e-mail, gênero, data de nascimento e ranking nunca chegam aqui.
public sealed record ContextoPrompt(
    string ClienteCodigo,
    IReadOnlyList<PreferenciaCliente> Preferencias,
    IReadOnlyList<CompraHistorico> Historico,
    IReadOnlyList<LivroResumo> Citados,
    IReadOnlyList<LivroResumo> Candidatos,
    string Pergunta)
{
    public static ContextoPrompt De(string clienteCodigo, string pergunta, ResultadoSelecao selecao) =>
        new(clienteCodigo, selecao.Preferencias, selecao.Historico, selecao.Citados, selecao.Candidatos, pergunta);
}

// Contrato do chatbot, seção 2. É a ÚNICA classe que monta o prompt:
// o chat (inferência) e o gerador de dataset (treino) chamam o mesmo código,
// então o modelo é treinado exatamente com o formato que vai receber em produção.
public static class PromptBuilder
{
    public const string VersaoContrato = "2.1";
    public const int MaximoPergunta = 300;
    public const int MaximoSinopse = 120;
    public const int MaximoHistorico = 10;

    // Quebras de linha sempre "\n" (e nunca as do sistema operacional), para o texto
    // ser idêntico no Windows, no Linux e no Colab.
    public static readonly string MensagemSistema = string.Join("\n", new[]
    {
        "Você é o assistente de recomendação de livros da livraria Entrelinhas.",
        "Responda sempre em português e somente em JSON, no formato",
        "{\"tipo\": \"...\", \"resposta\": \"...\", \"livros\": [ids], \"criterios\": {}}.",
        "Tipos: recomendacao, duvida, livro_inexistente, sem_resultados, premissa_inviavel, fora_do_tema.",
        "Nunca escreva títulos de livros: use o marcador {{livro:ID}}.",
        "Em \"criterios\", informe os critérios objetivos do pedido (categoria, autor, max_paginas, min_paginas); use {} se não houver.",
        "Use apenas os livros e os dados informados. Não invente informações.",
        "Se a situação descrita for impossível de realizar, não recomende livros."
    });

    private static readonly TimeZoneInfo Fuso = ObterFuso();

    // Inferência: sistema + usuário
    public static IReadOnlyList<MensagemPrompt> Montar(ContextoPrompt contexto) => new[]
    {
        new MensagemPrompt("system", MensagemSistema),
        new MensagemPrompt("user", MontarUsuario(contexto))
    };

    // Treino: as mesmas duas mensagens + a resposta esperada do assistente
    public static IReadOnlyList<MensagemPrompt> MontarComResposta(ContextoPrompt contexto, string respostaJson) =>
        Montar(contexto).Append(new MensagemPrompt("assistant", respostaJson)).ToList();

    public static string MontarUsuario(ContextoPrompt c)
    {
        var sb = new StringBuilder();

        sb.Append("Cliente: ").Append(Campo(c.ClienteCodigo)).Append('\n');
        sb.Append("Preferências: ").Append(FormatarPreferencias(c.Preferencias)).Append('\n');

        // Só as compras mais recentes, apresentadas da mais antiga para a mais nova
        var historico = c.Historico
            .OrderByDescending(h => h.DataCompra).ThenBy(h => h.Livro.Id)
            .Take(MaximoHistorico)
            .OrderBy(h => h.DataCompra).ThenBy(h => h.Livro.Id)
            .ToList();

        if (historico.Count == 0)
        {
            sb.Append("Histórico de compras: nenhum\n");
        }
        else
        {
            sb.Append("Histórico de compras:\n");
            foreach (var h in historico)
                sb.Append(Linha(h.Livro)).Append(" | comprado em ").Append(FormatarData(h.DataCompra)).Append('\n');
        }

        if (c.Citados.Count > 0)
        {
            sb.Append("Livros citados na pergunta:\n");
            foreach (var l in c.Citados)
                sb.Append(Linha(l)).Append(" | disponível: ").Append(l.Disponivel ? "sim" : "não").Append('\n');
        }

        if (c.Candidatos.Count > 0)
        {
            sb.Append("Candidatos:\n");
            foreach (var l in c.Candidatos)
                sb.Append(Linha(l)).Append(" | sinopse: ").Append(Truncar(Limpar(l.Sinopse), MaximoSinopse, reticencias: true)).Append('\n');
        }

        sb.Append("Pergunta: ").Append(Truncar(Limpar(c.Pergunta), MaximoPergunta, reticencias: false));
        return sb.ToString();
    }

    private static string Linha(LivroResumo l) =>
        $"- id {l.Id} | {Campo(l.Titulo)} | {Campo(l.Autor)} | {Campo(l.Categoria)} | {l.NumeroPaginas} págs";

    private static string FormatarPreferencias(IReadOnlyList<PreferenciaCliente> preferencias)
    {
        var itens = preferencias.Where(p => p.Tipo == TipoPreferencia.Categoria).Select(p => Campo(p.Valor))
            .Concat(preferencias.Where(p => p.Tipo == TipoPreferencia.Autor).Select(p => "autor: " + Campo(p.Valor)))
            .Where(v => v.Length > 0)
            .Distinct()
            .ToList();

        // Ordem fixa: a mesma entrada sempre gera o mesmo texto
        var categorias = itens.Where(v => !v.StartsWith("autor: ")).OrderBy(v => v, StringComparer.Ordinal);
        var autores = itens.Where(v => v.StartsWith("autor: ")).OrderBy(v => v, StringComparer.Ordinal);
        var ordenados = categorias.Concat(autores).ToList();

        return ordenados.Count == 0 ? "nenhuma" : string.Join("; ", ordenados);
    }

    public static string FormatarData(DateTime dataCompra)
    {
        var utc = dataCompra.Kind == DateTimeKind.Local
            ? dataCompra.ToUniversalTime()
            : DateTime.SpecifyKind(dataCompra, DateTimeKind.Utc);
        return TimeZoneInfo.ConvertTimeFromUtc(utc, Fuso).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    // Campos do catálogo: sem "|" (separador do formato) e sem quebras de linha
    private static string Campo(string? texto) => Limpar(texto).Replace('|', '/');

    // Remove caracteres de controle e quebras de linha (o cliente não consegue "criar" linhas ou blocos
    // novos no prompt) e remove "{{" e "}}" (marcadores só podem ser escritos pelo modelo).
    private static string Limpar(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return string.Empty;
        var semControle = new string(texto.Select(ch => char.IsControl(ch) ? ' ' : ch).ToArray());
        var compacto = string.Join(' ', semControle.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        return compacto.Replace("{{", string.Empty).Replace("}}", string.Empty);
    }

    private static string Truncar(string texto, int maximo, bool reticencias)
    {
        if (texto.Length <= maximo) return texto;
        return reticencias
            ? texto[..(maximo - 3)].TrimEnd() + "..."
            : texto[..maximo].TrimEnd();
    }

    private static TimeZoneInfo ObterFuso()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo"); }
        catch (TimeZoneNotFoundException) { return TimeZoneInfo.FindSystemTimeZoneById("E. South America Standard Time"); }
    }
}
