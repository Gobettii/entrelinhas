// RNF0044 (IA): espelha os DTOs de ChatService.cs (JSON em camelCase)

export type PapelMensagem = "cliente" | "assistente";

export interface LivroChat {
  id: number;
  titulo: string;
  autor: string;
  categoria: string;
  numeroPaginas: number;
  precoVenda: number;
}

// POST /api/chat/{clienteId}/mensagens
export interface RespostaChat {
  mensagemId: number;
  texto: string;
  tipo: string | null;
  livros: LivroChat[];
}

// GET /api/chat/{clienteId}/mensagens
export interface MensagemChat {
  id: number;
  papel: PapelMensagem;
  texto: string;
  dataCriacao: string;
  livros: LivroChat[];
  util: boolean | null;
}
