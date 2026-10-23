namespace Entrelinhas.Api.Models;

public enum StatusPedido
{
    EmProcessamento,
    Aprovada,    // RN0038
    Reprovada,   // RN0038
    EmTransporte, // RF0039
    Entregue,    // RF0040
    EmTroca,         // RN0041: troca de toda a compra
    TrocaAutorizada, // RF0042
    Trocado          // RN0042
}

public enum TipoPagamento
{
    CartaoCredito,
    CupomTroca,
    CupomPromocional
}

public class EnderecoEntregaPedido
{
    public string Nome { get; set; } = string.Empty;
    public string TipoResidencia { get; set; } = string.Empty;
    public string TipoLogradouro { get; set; } = string.Empty;
    public string Logradouro { get; set; } = string.Empty;
    public string Numero { get; set; } = string.Empty;
    public string Complemento { get; set; } = string.Empty;
    public string Bairro { get; set; } = string.Empty;
    public string Cep { get; set; } = string.Empty;
    public string Cidade { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
    public string Pais { get; set; } = string.Empty;
}

public class Pedido
{
    public int Id { get; set; }
    public int ClienteId { get; set; }
    public Cliente? Cliente { get; set; }
    public DateTime DataCriacao { get; set; }
    public StatusPedido Status { get; set; }
    public decimal Subtotal { get; set; }
    public decimal Frete { get; set; }
    public decimal Total { get; set; }
    public EnderecoEntregaPedido EnderecoEntrega { get; set; } = new();
    public List<ItemPedido> Itens { get; set; } = new();
    public List<PagamentoPedido> Pagamentos { get; set; } = new();
    public List<HistoricoStatusPedido> Historico { get; set; } = new();
    public int? CupomTrocaGeradoId { get; set; } // RN0036: cupom com a diferença, gerado na aprovação
    public Cupom? CupomTrocaGerado { get; set; }
}

// Cada mudança de status do pedido fica registrada
public class HistoricoStatusPedido
{
    public int Id { get; set; }
    public int PedidoId { get; set; }
    public StatusPedido Status { get; set; }
    public DateTime DataHora { get; set; }
    public string Observacao { get; set; } = string.Empty;
}

public class ItemPedido
{
    public int Id { get; set; }
    public int PedidoId { get; set; }
    public int LivroId { get; set; }
    public Livro? Livro { get; set; }
    public int Quantidade { get; set; }
    public decimal PrecoUnitario { get; set; }
}

public class PagamentoPedido
{
    public int Id { get; set; }
    public int PedidoId { get; set; }
    public TipoPagamento Tipo { get; set; }
    public decimal Valor { get; set; }
    public string Descricao { get; set; } = string.Empty;
}