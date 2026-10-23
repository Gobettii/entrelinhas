namespace Entrelinhas.Api.Models;

public enum TipoCupom
{
    Troca,
    Promocional
}

public class Cupom
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public TipoCupom Tipo { get; set; }
    public decimal Valor { get; set; }
    public int? ClienteId { get; set; } // cupom de troca pertence a um cliente
    public bool Utilizado { get; set; }
}