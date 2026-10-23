namespace Entrelinhas.Api.DTOs;
public record EnderecoResponseDto
{
    public int Id { get; init; }
    public string Nome { get; init; } // RF0026 - frase curta identificadora
    public string TipoEndereco { get; init; } // "Cobranca" ou "Entrega", convertido pro enum no service
    public string TipoLogradouro { get; init; }
    public string TipoDeResidencia { get; init; }
    public string Logradouro { get; init; }
    public string Numero { get; init; }
    public string Complemento { get; init; }
    public string Bairro { get; init; }
    public string Cidade { get; init; }
    public string Estado { get; init; }
    public string Cep { get; init; }
    public string Pais { get; init; } = "Brasil";
    public string? Observacao { get; init; } // opcional, RN0023
}