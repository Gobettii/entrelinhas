public record CartaoCreditoDto
{
    public string Numero { get; init; }
    public string NomeTitular { get; init; }
    public DateOnly DataValidade { get; init; }
    public string Bandeira { get; init; }
    public bool Preferencial { get; init; }
    public string CodigoSeguranca { get; init; }
}