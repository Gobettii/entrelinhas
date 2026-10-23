namespace Entrelinhas.Api.DTOs;
public record ClienteCreateDto
{
    public string Nome { get; init; }
    public string Genero { get; init; }
    public DateOnly DataNascimento { get; init; }
    public string Cpf { get; init; }
    public string Email { get; init; }
    public string Senha { get; init; }
    public string ConfirmarSenha { get; init; }
    public string TelefoneTipo { get; init; }
    public string TelefoneDdd { get; init; }
    public string TelefoneNumero { get; init; }
    public List<EnderecoDto> Enderecos { get; init; } = new();
    public List<CartaoCreditoDto> CartoesCredito { get; init; } = new();
}