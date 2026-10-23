// Pedido de troca e notificação como devolvidos pela API

export type StatusTroca = "EM TROCA" | "TROCA AUTORIZADA" | "TROCADO";

export const statusTroca: StatusTroca[] = ["EM TROCA", "TROCA AUTORIZADA", "TROCADO"];

export interface ItemTroca {
  livroId: number;
  titulo: string;
  quantidade: number;
  precoUnitario: number;
}

export interface Troca {
  id: number;
  pedidoId: number;
  clienteId: number;
  clienteNome: string;
  tipo: "Item" | "Compra";
  status: StatusTroca;
  motivo: string;
  dataSolicitacao: string;
  retornaEstoque: boolean | null;
  valor: number;
  itens: ItemTroca[];
  cupomGerado: { codigo: string; valor: number } | null;
}

export interface Notificacao {
  id: number;
  clienteId: number;
  mensagem: string;
  lida: boolean;
  dataCriacao: string;
}

export function corDoStatusTroca(status: StatusTroca): "warning" | "info" | "success" {
  switch (status) {
    case "EM TROCA": return "warning";
    case "TROCA AUTORIZADA": return "info";
    default: return "success";
  }
}
