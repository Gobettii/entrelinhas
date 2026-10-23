using Entrelinhas.Api.Exceptions;

namespace Entrelinhas.Api.Services;

// RF0034 - o DRS não define a fórmula. Critério adotado:
// tarifa da região (1º dígito do CEP) + R$ 2,00 por unidade.
public static class FreteCalculator
{
    private const decimal ValorPorUnidade = 2.00m;

    public static decimal Calcular(string cep, int quantidadeTotal)
    {
        var digitos = new string((cep ?? string.Empty).Where(char.IsDigit).ToArray());
        if (digitos.Length != 8)
        {
            throw new ValidacaoException("CEP inválido para o cálculo do frete.");
        }

        var tarifaRegiao = digitos[0] switch
        {
            '0' or '1' => 12.00m,        // SP
            '2' or '3' => 18.00m,        // RJ, ES, MG
            '4' or '5' or '6' => 28.00m, // Nordeste e Norte
            '7' => 24.00m,               // Centro-Oeste
            _ => 20.00m                  // Sul (8 e 9)
        };

        return tarifaRegiao + ValorPorUnidade * quantidadeTotal;
    }
}