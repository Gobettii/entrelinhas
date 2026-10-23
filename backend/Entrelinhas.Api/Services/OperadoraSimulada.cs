using Entrelinhas.Api.Models;

namespace Entrelinhas.Api.Services;

public record ResultadoOperadora(bool Aprovada, string Motivo);

// RN0037 - substitui o gateway de pagamento (permitido pelo comentário do professor na RN0037).
// Regra simulada: cartão com número terminado em 0000 é recusado.
// Cupons: revalida a veracidade (registrado na base, valor positivo e, se de troca, do próprio cliente).
// A validade do cupom não é verificada porque o modelo de Cupom não tem data de validade (decisão declarada).
public static class OperadoraSimulada
{
    private const string FinalRecusado = "0000";

    public static ResultadoOperadora Validar(int clienteId, IEnumerable<string> numerosCartoes, IEnumerable<Cupom> cupons)
    {
        foreach (var cupom in cupons)
        {
            if (cupom.Id <= 0 || cupom.Valor <= 0)
                return new ResultadoOperadora(false, $"Cupom {cupom.Codigo} não reconhecido.");
            if (cupom.Tipo == TipoCupom.Troca && cupom.ClienteId != clienteId)
                return new ResultadoOperadora(false, $"Cupom {cupom.Codigo} não pertence ao cliente.");
        }

        foreach (var numero in numerosCartoes)
        {
            if (numero.EndsWith(FinalRecusado))
                return new ResultadoOperadora(false, $"Pagamento recusado pela operadora: cartão final {FinalRecusado}.");
        }

        return new ResultadoOperadora(true, "Pagamento aprovado pela operadora.");
    }
}
