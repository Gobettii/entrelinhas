import type { Livro } from "./Livro";

export interface CarrinhoItem {
  livro: Livro;
  quantidade: number;
}