namespace Entrelinhas.Api.DTOs;

public record SerieCategoriaDto
{
    public string Categoria { get; init; } = string.Empty;
    public List<decimal> Valores { get; init; } = new(); // um valor por mês, na ordem de Meses (RN0073: 0 sem venda)
}

// RF0055 / RF0057 / RN0071: vendas por categoria agrupadas por mês
public record AnaliseVendasResponseDto
{
    public string Inicio { get; init; } = string.Empty; // yyyy-MM-dd
    public string Fim { get; init; } = string.Empty;    // yyyy-MM-dd
    public List<string> Meses { get; init; } = new();   // yyyy-MM, do início ao fim
    public List<SerieCategoriaDto> Series { get; init; } = new();
}

public record SeedAnaliseResponseDto
{
    public int ClienteId { get; init; }
    public string Inicio { get; init; } = string.Empty; // yyyy-MM-dd: 1º dia do primeiro mês da massa
    public string Fim { get; init; } = string.Empty;    // yyyy-MM-dd: último dia do último mês da massa
    public List<string> Categorias { get; init; } = new();
    // Total ENTREGUE esperado por categoria e mês (yyyy-MM), calculado a partir dos pedidos da massa
    public Dictionary<string, Dictionary<string, decimal>> Esperado { get; init; } = new();
}
