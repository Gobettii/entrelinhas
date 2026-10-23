namespace Entrelinhas.Api.DTOs;

public record ItemPedidoDto
{
    public int LivroId { get; init; }
    public int Quantidade { get; init; }
}

public record PagamentoCartaoDto
{
    public int? CartaoId { get; init; }            // cartão já cadastrado no perfil
    public CartaoCreditoDto? NovoCartao { get; init; } // ou um cartão novo
    public bool IncorporarAoPerfil { get; init; }
    public decimal Valor { get; init; }
}

public record PedidoCreateDto
{
    public int ClienteId { get; init; }
    public List<ItemPedidoDto> Itens { get; init; } = new();
    public int? EnderecoEntregaId { get; init; }        // endereço já cadastrado
    public EnderecoDto? NovoEnderecoEntrega { get; init; } // ou um endereço novo
    public bool IncorporarEnderecoAoPerfil { get; init; }
    public List<PagamentoCartaoDto> Cartoes { get; init; } = new();
    public List<string> CodigosCupons { get; init; } = new();
}

public record ItemPedidoResponseDto
{
    public int LivroId { get; init; }
    public string Titulo { get; init; } = string.Empty;
    public int Quantidade { get; init; }
    public decimal PrecoUnitario { get; init; }
}

public record PagamentoResponseDto
{
    public string Tipo { get; init; } = string.Empty;
    public decimal Valor { get; init; }
    public string Descricao { get; init; } = string.Empty;
}

public record HistoricoStatusResponseDto
{
    public string Status { get; init; } = string.Empty;
    public DateTime DataHora { get; init; }
    public string Observacao { get; init; } = string.Empty;
}

public record PedidoResponseDto
{
    public int Id { get; init; }
    public int ClienteId { get; init; }
    public string ClienteNome { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public DateTime DataCriacao { get; init; }
    public decimal Subtotal { get; init; }
    public decimal Frete { get; init; }
    public decimal Total { get; init; }
    public string EnderecoEntrega { get; init; } = string.Empty;
    public List<ItemPedidoResponseDto> Itens { get; init; } = new();
    public List<PagamentoResponseDto> Pagamentos { get; init; } = new();
    public CupomResponseDto? CupomTrocaGerado { get; init; }
    public List<HistoricoStatusResponseDto> Historico { get; init; } = new();
}