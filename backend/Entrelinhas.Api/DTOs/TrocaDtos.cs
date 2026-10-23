namespace Entrelinhas.Api.DTOs;

public record ItemTrocaDto
{
    public int LivroId { get; init; }
    public int Quantidade { get; init; }
}

public record TrocaCreateDto
{
    public int PedidoId { get; init; }
    public int ClienteId { get; init; }
    public string Tipo { get; init; } = string.Empty; // "Item" ou "Compra"
    public List<ItemTrocaDto> Itens { get; init; } = new(); // só para Tipo = Item
    public string Motivo { get; init; } = string.Empty;
}

public record ConfirmarRecebimentoDto
{
    public bool RetornaEstoque { get; init; } // RF0044
}

public record ItemTrocaResponseDto
{
    public int LivroId { get; init; }
    public string Titulo { get; init; } = string.Empty;
    public int Quantidade { get; init; }
    public decimal PrecoUnitario { get; init; }
}

public record TrocaResponseDto
{
    public int Id { get; init; }
    public int PedidoId { get; init; }
    public int ClienteId { get; init; }
    public string ClienteNome { get; init; } = string.Empty;
    public string Tipo { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string Motivo { get; init; } = string.Empty;
    public DateTime DataSolicitacao { get; init; }
    public bool? RetornaEstoque { get; init; }
    public decimal Valor { get; init; }
    public List<ItemTrocaResponseDto> Itens { get; init; } = new();
    public CupomResponseDto? CupomGerado { get; init; }
}

public record NotificacaoResponseDto
{
    public int Id { get; init; }
    public int ClienteId { get; init; }
    public string Mensagem { get; init; } = string.Empty;
    public bool Lida { get; init; }
    public DateTime DataCriacao { get; init; }
}
