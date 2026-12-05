using System.Globalization;
using System.Text;

namespace Entrelinhas.Api.Services.Chatbot;

// Compara textos sem depender de maiúsculas, acentos ou pontuação.
// "Ficção Científica!" -> "ficcao cientifica"
public static class TextoNormalizador
{
    public static string Normalizar(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return string.Empty;

        var decomposto = texto.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposto.Length);
        foreach (var c in decomposto)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue; // remove o acento
            sb.Append(char.IsLetterOrDigit(c) ? char.ToLowerInvariant(c) : ' ');
        }

        return string.Join(' ', sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    // Procura a frase como palavras inteiras ("anel" não casa com "panela").
    // Os dois textos já devem estar normalizados.
    public static bool ContemFrase(string textoNormalizado, string fraseNormalizada)
    {
        if (fraseNormalizada.Length == 0) return false;
        return (" " + textoNormalizado + " ").Contains(" " + fraseNormalizada + " ");
    }
}
