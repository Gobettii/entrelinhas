namespace Entrelinhas.Api.Models;

public enum TipoTroca
{
    Item,   // RN0041: item(ns) selecionado(s) para troca
    Compra  // RN0041: troca de toda a compra
}

public enum StatusTroca
{
    EmTroca,          // RN0041
    TrocaAutorizada,  // RF0042
    Trocado           // RN0042
}

// RN0041: todo item selecionado para troca gera um pedido de troca
public class PedidoTroca
{
    public int Id { get; set; }
    public int PedidoId { get; set; }
    public Pedido? Pedido { get; set; }
    public int ClienteId { get; set; }
    public TipoTroca Tipo { get; set; }
    public StatusTroca Status { get; set; }
    public string Motivo { get; set; } = string.Empty;
    public DateTime DataSolicitacao { get; set; }
    public bool? RetornaEstoque { get; set; } // RF0044: informado pelo administrador no recebimento
    public int? CupomGeradoId { get; set; }   // RF0045
    public Cupom? CupomGerado { get; set; }
    public List<ItemTroca> Itens { get; set; } = new();
}

public class ItemTroca
{
    public int Id { get; set; }
    public int PedidoTrocaId { get; set; }
    public int LivroId { get; set; }
    public Livro? Livro { get; set; }
    public int Quantidade { get; set; }
    public decimal PrecoUnitario { get; set; } // preço pago na compra
}

// RN0046: notificação ao cliente
public class Notificacao
{
    public int Id { get; set; }
    public int ClienteId { get; set; }
    public string Mensagem { get; set; } = string.Empty;
    public bool Lida { get; set; }
    public DateTime DataCriacao { get; set; }
}
