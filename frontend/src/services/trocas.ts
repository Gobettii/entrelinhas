import { api } from "./api";
import type { Notificacao, StatusTroca, Troca } from "../types/Troca";

export interface SolicitacaoTroca {
  pedidoId: number;
  clienteId: number;
  tipo: "Item" | "Compra";
  itens: { livroId: number; quantidade: number }[];
  motivo: string;
}

// RF0041 / RN0041 / RN0043
export async function solicitarTroca(solicitacao: SolicitacaoTroca): Promise<Troca> {
  const { data } = await api.post("/Trocas", solicitacao);
  return data;
}

// RF0043
export async function listarTrocas(filtro: { status?: StatusTroca; clienteId?: number | string; pedidoId?: number } = {}): Promise<Troca[]> {
  const { data } = await api.get("/Trocas", { params: filtro });
  return data;
}

// RF0042 / RN0046
export async function autorizarTroca(id: number): Promise<Troca> {
  const { data } = await api.put(`/Trocas/${id}/autorizar`);
  return data;
}

// RF0044 / RN0042 / RF0045 / RF0054
export async function confirmarRecebimentoTroca(id: number, retornaEstoque: boolean): Promise<Troca> {
  const { data } = await api.put(`/Trocas/${id}/confirmar-recebimento`, { retornaEstoque });
  return data;
}

export async function listarNotificacoes(clienteId: number | string): Promise<Notificacao[]> {
  const { data } = await api.get("/Notificacoes", { params: { clienteId } });
  return data;
}

export async function marcarNotificacaoComoLida(id: number): Promise<Notificacao> {
  const { data } = await api.put(`/Notificacoes/${id}/lida`);
  return data;
}
