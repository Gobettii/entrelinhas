import axios from "axios";
import { api, mensagemDeErro } from "./api";
import type { MensagemChat, RespostaChat } from "../types/Chat";

export const MAXIMO_PERGUNTA = 300;

// O modelo local pode levar dezenas de segundos; o backend espera até 120 s pelo Ollama
const TIMEOUT_ENVIO_MS = 130_000;

export async function listarMensagens(clienteId: number): Promise<MensagemChat[]> {
  const { data } = await api.get<MensagemChat[]>(`/chat/${clienteId}/mensagens`);
  return data;
}

export async function enviarPergunta(clienteId: number, pergunta: string): Promise<RespostaChat> {
  const { data } = await api.post<RespostaChat>(
    `/chat/${clienteId}/mensagens`,
    { pergunta },
    { timeout: TIMEOUT_ENVIO_MS },
  );
  return data;
}

// Reavaliar altera a avaliação existente (204 sem corpo)
export async function avaliarResposta(clienteId: number, mensagemId: number, util: boolean): Promise<void> {
  await api.post(`/chat/${clienteId}/mensagens/${mensagemId}/feedback`, { util });
}

// 400 traz texto puro; 404 vem sem corpo; sem resposta = falha de rede ou tempo esgotado
export function erroDoChat(err: unknown, padrao: string): string {
  if (axios.isAxiosError(err)) {
    if (!err.response) {
      return err.code === "ECONNABORTED"
        ? "O assistente demorou demais para responder. Tente novamente."
        : "Não foi possível falar com o servidor. Verifique sua conexão e tente novamente.";
    }
    if (err.response.status === 404) return "Cliente ou mensagem não encontrados.";
  }
  return mensagemDeErro(err, padrao);
}
