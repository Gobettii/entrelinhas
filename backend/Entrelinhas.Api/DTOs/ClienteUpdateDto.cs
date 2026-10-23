namespace Entrelinhas.Api.DTOs
{
    public record ClienteUpdateDto
    {
        public string Nome { get; init; }
        public string Genero { get; init; }
        public DateOnly DataNascimento { get; init; }
        public string Cpf { get; init; }
        public string Email { get; init; }
        public string TelefoneTipo { get; init; }
        public string TelefoneDdd { get; init; }
        public string TelefoneNumero { get; init; }

    }
}