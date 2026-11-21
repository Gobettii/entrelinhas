import axios from "axios";
import { api, mensagemDeErro } from "./api";
import type { OpcoesPreferencia, OrigemPreferencia, Preferencia, TipoPreferencia } from "../types/Preferencia";

export async function listarPreferencias(clienteId: number): Promise<Preferencia[]> {
  const { data } = await api.get<Preferencia[]>(`/preferencias/${clienteId}`);
  return data;
}

// Idempotente: se já existe, o backend devolve a existente (sem trocar a origem)
export async function adicionarPreferencia(
  clienteId: number,
  preferencia: { tipo: TipoPreferencia; valor: string; origem: OrigemPreferencia },
): Promise<Preferencia> {
  const { data } = await api.post<Preferencia>(`/preferencias/${clienteId}`, preferencia);
  return data;
}

export async function removerPreferencia(clienteId: number, id: number): Promise<void> {
  await api.delete(`/preferencias/${clienteId}/${id}`);
}

export async function listarOpcoesPreferencia(): Promise<OpcoesPreferencia> {
  const { data } = await api.get<OpcoesPreferencia>("/preferencias/opcoes");
  return data;
}

// 400 traz texto puro; 404 vem sem texto útil; sem resposta = falha de rede
export function erroDePreferencia(err: unknown, padrao: string): string {
  if (axios.isAxiosError(err)) {
    if (!err.response) return "Não foi possível falar com o servidor. Verifique sua conexão e tente novamente.";
    if (err.response.status === 404) return "Cliente ou preferência não encontrados.";
  }
  return mensagemDeErro(err, padrao);
}
