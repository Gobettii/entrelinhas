namespace Entrelinhas.Api.DTOs;

public record ItemCarrinhoCreateDto
{
    public int LivroId { get; init; }
    public int Quantidade { get; init; }
}

public record ItemCarrinhoUpdateDto
{
    public int Quantidade { get; init; }
}

public record ItemCarrinhoResponseDto
{
    public int LivroId { get; init; }
    public string Titulo { get; init; } = string.Empty;
    public decimal PrecoUnitario { get; init; }
    public int Quantidade { get; init; }
    public DateTime ExpiraEm { get; init; }
    public bool Expirado { get; init; } // RNF0042: removido do carrinho pelo prazo
}

public record CarrinhoResponseDto
{
    public int ClienteId { get; init; }
    public List<ItemCarrinhoResponseDto> Itens { get; init; } = new();
    public DateTime? ExpiraEm { get; init; }      // prazo dos itens ativos (relativo ao último incluído)
    public int TempoBloqueioMinutos { get; init; } // parâmetro do sistema (RN0044)
    public int AvisoAntesMinutos { get; init; }    // RN0044: aviso antes de expirar
    public List<string> Avisos { get; init; } = new(); // RN0032: mudanças de estoque desde a inclusão
}
