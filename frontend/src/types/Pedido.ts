import type { CarrinhoItem } from "./Carrinho";
import type { Endereco } from "./Endereco";
import type { Cupom } from "./Cupom";


export type StatusPedido =
  | "EM_ABERTO" | "EM_PROCESSAMENTO" | "PAGAMENTO_REALIZADO" | "EM_TRANSITO"
  | "ENTREGUE" | "CANCELADO" | "TROCA_SOLICITADA" | "TROCA_ACEITA"
  | "TROCA_NEGADA" | "ITEM_ENVIADO" | "ITEM_RECEBIDO" | "TROCA_PROCESSADA";

export interface Pedido {
  id: string;
  clienteId: string;
  itens: CarrinhoItem[];
  endereco: Endereco;
  total: number;
  status: StatusPedido;
  dataCriacao: string;
  recebimentoConfirmado: boolean;
  motivoTroca?: string;
  itemTrocaId?: number;
  itemTrocaQuantidade?: number;
  cartoesUsados: string[];
  cuponsAplicados: Cupom[];
  parcelas: number;
  itemVoltouEstoque?: boolean;
}

export const statusLabels: Record<StatusPedido, string> = {
  EM_ABERTO: "Em aberto", EM_PROCESSAMENTO: "Em processamento", PAGAMENTO_REALIZADO: "Pagamento realizado",
  EM_TRANSITO: "Em trânsito", ENTREGUE: "Entregue", CANCELADO: "Cancelado",
  TROCA_SOLICITADA: "Troca solicitada", TROCA_ACEITA: "Troca aceita", TROCA_NEGADA: "Troca negada",
  ITEM_ENVIADO: "Item enviado para troca", ITEM_RECEBIDO: "Item recebido", TROCA_PROCESSADA: "Troca processada",
};

export const proximosStatusAdmin: Record<StatusPedido, StatusPedido[]> = {
  EM_ABERTO: ["EM_PROCESSAMENTO"],
  EM_PROCESSAMENTO: ["PAGAMENTO_REALIZADO"],
  PAGAMENTO_REALIZADO: ["EM_TRANSITO"],
  EM_TRANSITO: ["ENTREGUE"],
  ENTREGUE: [],
  CANCELADO: [],
  TROCA_SOLICITADA: ["TROCA_ACEITA", "TROCA_NEGADA"],
  TROCA_ACEITA: [],
  TROCA_NEGADA: [],
  ITEM_ENVIADO: ["ITEM_RECEBIDO"],
  ITEM_RECEBIDO: ["TROCA_PROCESSADA"],
  TROCA_PROCESSADA: [],
};

export const statusAnterior: Partial<Record<StatusPedido, StatusPedido>> = {
  EM_PROCESSAMENTO: "EM_ABERTO",
  PAGAMENTO_REALIZADO: "EM_PROCESSAMENTO",
  EM_TRANSITO: "PAGAMENTO_REALIZADO",
  ENTREGUE: "EM_TRANSITO",
  TROCA_ACEITA: "TROCA_SOLICITADA",
  TROCA_NEGADA: "TROCA_SOLICITADA",
  ITEM_RECEBIDO: "ITEM_ENVIADO",
  TROCA_PROCESSADA: "ITEM_RECEBIDO",
};