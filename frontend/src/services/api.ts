import axios from "axios";

export const api = axios.create({
  baseURL: "http://localhost:5128/api",
});

// O backend devolve as mensagens de regra de negócio como texto puro (HTTP 400)
export function mensagemDeErro(err: unknown, padrao = "Ocorreu um erro ao processar a solicitação."): string {
  if (axios.isAxiosError(err) && typeof err.response?.data === "string" && err.response.data) {
    return err.response.data;
  }
  return padrao;
}