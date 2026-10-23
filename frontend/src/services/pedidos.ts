import { api } from "./api";
import type { Pedido, StatusPedido } from "../types/Pedido";

export async function listarPedidos(filtro: { clienteId?: number | string; status?: StatusPedido } = {}): Promise<Pedido[]> {
  const { data } = await api.get("/Pedidos", { params: filtro });
  return data;
}

// RF0039 / RN0039: APROVADA -> EM TRANSPORTE
export async function despacharPedido(id: number): Promise<Pedido> {
  const { data } = await api.put(`/Pedidos/${id}/despachar`);
  return data;
}

// RF0040 / RN0040: EM TRANSPORTE -> ENTREGUE
export async function confirmarEntregaPedido(id: number): Promise<Pedido> {
  const { data } = await api.put(`/Pedidos/${id}/entregar`);
  return data;
}
