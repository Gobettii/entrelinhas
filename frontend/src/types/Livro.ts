export interface Livro {
  id: number;
  titulo: string;
  autor: string;
  anoPublicacao: number;
  categoria: string;
  preco: number;
  capa: string;
  sinopse: string;
  destaque?: boolean;
  estoque?: number;
}