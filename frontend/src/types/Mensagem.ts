export interface Mensagem {
  id: string;
  autor: "usuario" | "bot";
  texto: string;
}