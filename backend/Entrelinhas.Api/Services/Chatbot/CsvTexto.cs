using System.Text;

namespace Entrelinhas.Api.Services.Chatbot;

// CSV com ";" no padrão usual: campo com ";", aspas ou quebra de linha vai entre aspas, e aspas viram "".
public static class CsvTexto
{
    public const char Separador = ';';

    public static string Campo(string? valor)
    {
        var s = valor ?? string.Empty;
        return s.IndexOfAny(new[] { Separador, '"', '\n', '\r' }) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
    }

    public static string Linha(IEnumerable<string?> campos) => string.Join(Separador, campos.Select(Campo));

    // Registros do CSV (aceita campos entre aspas com ";", aspas dobradas e quebras de linha); ignora o BOM e
    // linhas totalmente vazias. Cada registro traz o número da linha física em que começa.
    public static List<(int Linha, List<string> Campos)> Ler(string texto)
    {
        var registros = new List<(int, List<string>)>();
        var campos = new List<string>();
        var campo = new StringBuilder();
        var aspas = false;
        var linha = 1;
        var inicio = 1;

        texto = texto.TrimStart('﻿');
        for (var i = 0; i < texto.Length; i++)
        {
            var c = texto[i];
            if (aspas)
            {
                if (c == '"')
                {
                    if (i + 1 < texto.Length && texto[i + 1] == '"') { campo.Append('"'); i++; }
                    else aspas = false;
                }
                else
                {
                    if (c == '\n') linha++;
                    campo.Append(c);
                }
            }
            else if (c == '"') aspas = true;
            else if (c == Separador) { campos.Add(campo.ToString()); campo.Clear(); }
            else if (c == '\r') { }
            else if (c == '\n')
            {
                campos.Add(campo.ToString()); campo.Clear();
                if (!(campos.Count == 1 && campos[0].Length == 0)) registros.Add((inicio, campos));
                campos = new List<string>();
                linha++;
                inicio = linha;
            }
            else campo.Append(c);
        }

        if (campo.Length > 0 || campos.Count > 0)
        {
            campos.Add(campo.ToString());
            if (!(campos.Count == 1 && campos[0].Length == 0)) registros.Add((inicio, campos));
        }
        return registros;
    }
}
