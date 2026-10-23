namespace Entrelinhas.Api.DTOs;

public record ClienteResponseDto
{
    public int Id { get; init; }
    public string Codigo { get; init; }
    public string Nome { get; init; }
    public string Genero { get; init; }
    public DateOnly DataNascimento { get; init; }
    public string Cpf { get; init; }
    public string Email { get; init; }
    public string TelefoneTipo { get; init; }
    public string TelefoneDdd { get; init; }
    public string TelefoneNumero { get; init; }
    public bool Ativo { get; init; }
    public int Ranking { get; init; }
    public List<EnderecoResponseDto> Enderecos { get; init; } = new();
    public List<CartaoCreditoResponseDto> Cartoes { get; init; } = new();
}