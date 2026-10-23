namespace Entrelinhas.Api.DTOs;
public record CartaoCreditoResponseDto
{
    public int Id { get; init; }
    public string Numero { get; init; }
    public string Bandeira { get; init; }
    public string NomeTitular { get; init; }
    public DateOnly DataValidade { get; init; }
    public bool Preferencial { get; init; }
}
