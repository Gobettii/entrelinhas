namespace Entrelinhas.Api.Models;

// RF0026 / RN0021 / RN0022 / RN0023
public class Endereco
{
    public int Id { get; set; }
    public int ClienteId { get; set; }
    public Cliente? Cliente { get; set; }

    public string Nome { get; set; } = string.Empty; // frase curta identificadora - RF0026
    public TipoEndereco Tipo { get; set; }
    public string TipoResidencia { get; set; } = string.Empty;
    public string TipoLogradouro { get; set; } = string.Empty;
    public string Logradouro { get; set; } = string.Empty;
    public string Numero { get; set; } = string.Empty;
    public string Bairro { get; set; } = string.Empty;
    public string Cep { get; set; } = string.Empty;
    public string Cidade { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
    public string Pais { get; set; } = string.Empty;
    public string? Observacoes { get; set; } // opcional - RN0023
    public string Complemento { get; set; } = string.Empty;
}