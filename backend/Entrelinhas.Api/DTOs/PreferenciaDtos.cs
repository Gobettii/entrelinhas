namespace Entrelinhas.Api.DTOs;

// RNF0044 (IA): preferências de leitura do cliente (critério e do enunciado).
// Tipo e Origem trafegam como texto ("Categoria"/"Autor", "Perfil"/"Conversa"); a API serializa enums
// como número, e um conversor global mudaria também o StatusPedido.

public record PreferenciaCreateDto
{
    public string Tipo { get; init; } = string.Empty;
    public string Valor { get; init; } = string.Empty;
    public string Origem { get; init; } = string.Empty;
}

public record PreferenciaResponseDto
{
    public int Id { get; init; }
    public string Tipo { get; init; } = string.Empty;
    public string Valor { get; init; } = string.Empty;   // valor canônico, como está no catálogo
    public string Origem { get; init; } = string.Empty;
}

// Opções da tela de perfil: só de livros ativos, sem repetição, ordenadas
public record OpcoesPreferenciaDto
{
    public List<string> Categorias { get; init; } = new();
    public List<string> Autores { get; init; } = new();
}
