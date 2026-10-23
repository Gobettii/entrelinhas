namespace Entrelinhas.Api.Models;

// RNF0012 - log de toda operação de escrita
public class LogOperacao
{
    public int Id { get; set; }
    public DateTime DataHora { get; set; }
    public string Usuario { get; set; } = string.Empty;
    public string Entidade { get; set; } = string.Empty;
    public string Operacao { get; set; } = string.Empty;
    public string Dados { get; set; } = string.Empty;
}