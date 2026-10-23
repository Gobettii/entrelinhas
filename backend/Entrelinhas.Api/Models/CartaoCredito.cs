namespace Entrelinhas.Api.Models;

// RF0027 / RN0024 / RN0025
public class CartaoCredito
{
    public int Id { get; set; }
    public int ClienteId { get; set; }
    public Cliente? Cliente { get; set; }

    public string NumeroCartao { get; set; } = string.Empty; // considere tokenizar em produção real
    public string NomeImpresso { get; set; } = string.Empty;
    public string Bandeira { get; set; } = string.Empty; // RN0025 - deve existir na tabela Bandeira
    public string CodigoSeguranca { get; set; } = string.Empty;
    public bool Preferencial { get; set; } // RF0027 - um cartão preferencial por cliente

    public DateOnly DataValidade { get; set; }
}

// Tabela de domínio (RNF0013 - script de implantação deve popular esta tabela)
public class Bandeira
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty; // Visa, Mastercard, Elo...
}