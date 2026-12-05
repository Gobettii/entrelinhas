using System.Text.RegularExpressions;

namespace Entrelinhas.Api.Services.Chatbot;

public sealed record TextoMascarado(string Texto, int Ocorrencias);

// Contrato do chatbot, seção 7: o cliente pode escrever dados pessoais na própria pergunta.
// Esta máscara roda ANTES de a pergunta ir para o modelo, para o banco e para o dataset de treino.
// Limitação declarada: nomes próprios e endereços por extenso não são detectados por regras.
public static class MascaradorDados
{
    public const string Marcacao = "[DADO REMOVIDO]";

    // A ordem importa: padrões mais longos e específicos primeiro
    private static readonly Regex[] Padroes =
    {
        new(@"[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}", RegexOptions.Compiled),                              // e-mail
        new(@"(?<!\d)\d(?:[ \-]?\d){12,18}(?!\d)", RegexOptions.Compiled),                                              // cartão (13 a 19 dígitos)
        new(@"(?<!\d)\d{3}\.?\d{3}\.?\d{3}-?\d{2}(?!\d)", RegexOptions.Compiled),                                       // CPF
        new(@"(?<!\d)\d{5}-\d{3}(?!\d)", RegexOptions.Compiled),                                                        // CEP
        new(@"(?<!\d)(?:\+?55\s?)?(?:\(?\d{2}\)?\s?)?9?\d{4}[\-\s]?\d{4}(?!\d)", RegexOptions.Compiled),                // telefone
    };

    public static TextoMascarado Mascarar(string? texto)
    {
        if (string.IsNullOrEmpty(texto)) return new TextoMascarado(string.Empty, 0);

        var ocorrencias = 0;
        var resultado = texto;
        foreach (var padrao in Padroes)
        {
            resultado = padrao.Replace(resultado, _ =>
            {
                ocorrencias++;
                return Marcacao;
            });
        }
        return new TextoMascarado(resultado, ocorrencias);
    }
}
