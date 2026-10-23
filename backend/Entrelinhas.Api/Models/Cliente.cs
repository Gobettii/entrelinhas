namespace Entrelinhas.Api.Models;

// RF0021-RF0028 / RN0026
public class Cliente
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty; // RNF0035 - código único

    public string Nome { get; set; } = string.Empty;
    public string Genero { get; set; } = string.Empty;
    public DateOnly DataNascimento { get; set; }
    public string Cpf { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string SenhaHash { get; set; } = string.Empty; // RNF0033 - nunca texto puro

    public string TelefoneTipo { get; set; } = string.Empty;
    public string TelefoneDdd { get; set; } = string.Empty;
    public string TelefoneNumero { get; set; } = string.Empty;

    public bool Ativo { get; set; } = true; // RF0023
    public int Ranking { get; set; } = 0;   // RN0027

    public List<Endereco> Enderecos { get; set; } = new();       // RF0026
    public List<CartaoCredito> Cartoes { get; set; } = new();    // RF0027
}