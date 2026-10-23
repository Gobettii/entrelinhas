namespace Entrelinhas.Api.DTOs;

public record CupomCreateDto
{
    public string Codigo { get; init; } = string.Empty;
    public string Tipo { get; init; } = string.Empty; // "Troca" ou "Promocional"
    public decimal Valor { get; init; }
    public int? ClienteId { get; init; }
}

public record CupomResponseDto
{
    public int Id { get; init; }
    public string Codigo { get; init; } = string.Empty;
    public string Tipo { get; init; } = string.Empty;
    public decimal Valor { get; init; }
    public int? ClienteId { get; init; }
    public bool Utilizado { get; init; }
}