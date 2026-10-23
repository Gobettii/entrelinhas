// Pedido como devolvido pela API (PedidoResponseDto)

export type StatusPedido =
  | "EM PROCESSAMENTO" | "APROVADA" | "REPROVADA" | "EM TRANSPORTE" | "ENTREGUE"
  | "EM TROCA" | "TROCA AUTORIZADA" | "TROCADO";

export const statusPedido: StatusPedido[] = [
  "EM PROCESSAMENTO", "APROVADA", "REPROVADA", "EM TRANSPORTE", "ENTREGUE",
  "EM TROCA", "TROCA AUTORIZADA", "TROCADO",
];

export interface ItemPedido {
  livroId: number;
  titulo: string;
  quantidade: number;
  precoUnitario: number;
}

export interface PagamentoPedido {
  tipo: string;
  valor: number;
  descricao: string;
}

export interface HistoricoStatus {
  status: StatusPedido;
  dataHora: string;
  observacao: string;
}

export interface Pedido {
  id: number;
  clienteId: number;
  clienteNome: string;
  status: StatusPedido;
  dataCriacao: string;
  subtotal: number;
  frete: number;
  total: number;
  enderecoEntrega: string;
  itens: ItemPedido[];
  pagamentos: PagamentoPedido[];
  cupomTrocaGerado: { codigo: string; valor: number } | null;
  historico: HistoricoStatus[];
}

export function corDoStatus(status: StatusPedido): "default" | "primary" | "success" | "error" | "info" | "warning" {
  switch (status) {
    case "APROVADA": return "success";
    case "REPROVADA": return "error";
    case "EM TRANSPORTE": return "info";
    case "ENTREGUE": return "primary";
    case "EM TROCA": return "warning";
    case "TROCA AUTORIZADA": return "info";
    case "TROCADO": return "success";
    default: return "default";
  }
}

export function formatarData(iso: string): string {
  return new Date(iso).toLocaleString("pt-BR", { dateStyle: "short", timeStyle: "short" });
}
