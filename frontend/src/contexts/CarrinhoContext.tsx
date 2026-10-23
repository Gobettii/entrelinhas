import { createContext, useContext, useEffect, useState, type ReactNode } from "react";
import type { CarrinhoItem } from "../types/Carrinho";
import type { Livro } from "../types/Livro";
import { api, mensagemDeErro } from "../services/api";
import { useSessao } from "./SessaoContext";
import { useLivros } from "./LivrosContext";

interface CarrinhoContextType {
  itens: CarrinhoItem[];        // itens bloqueados (RN0044)
  expirados: CarrinhoItem[];    // RNF0042: removidos pelo prazo, exibidos na listagem
  expiraEm: string | null;      // fim do prazo dos itens bloqueados
  avisoAntesMinutos: number;    // RN0044: janela do aviso antes de expirar
  tempoBloqueioMinutos: number;
  avisos: string[];             // RN0032: mudanças de estoque desde a inclusão
  adicionarAoCarrinho: (livro: Livro, quantidade?: number) => Promise<string | null>;
  removerDoCarrinho: (livroId: number) => Promise<void>;
  atualizarQuantidade: (livroId: number, quantidade: number) => Promise<string | null>;
  readicionar: (livroId: number) => Promise<string | null>;
  recarregarCarrinho: () => Promise<void>;
  limparCarrinho: () => void;
  carrinhoVazio: () => boolean;
  obterTotalCarrinho: () => number;
  obterQuantidadeTotal: () => number;
}

interface ItemCarrinhoApi {
  livroId: number;
  titulo: string;
  precoUnitario: number;
  quantidade: number;
  expirado: boolean;
}

interface CarrinhoApi {
  itens: ItemCarrinhoApi[];
  expiraEm: string | null;
  tempoBloqueioMinutos: number;
  avisoAntesMinutos: number;
  avisos: string[];
}

const CarrinhoContext = createContext<CarrinhoContextType | null>(null);

// Carrinho guardado no servidor: os itens ficam bloqueados por um prazo parametrizado (RN0044)
export function CarrinhoProvider({ children }: { children: ReactNode }) {
  const { usuarioAtual } = useSessao();
  const { livros } = useLivros();
  const [carrinho, setCarrinho] = useState<CarrinhoApi | null>(null);

  const clienteId = usuarioAtual?.id;

  // Usa os dados do catálogo (capa, preço) quando o livro está carregado
  function paraItem(item: ItemCarrinhoApi): CarrinhoItem {
    const doCatalogo = livros.find((l) => l.id === item.livroId);
    const livro: Livro = doCatalogo ?? ({ id: item.livroId, titulo: item.titulo, preco: item.precoUnitario } as Livro);
    return { livro: { ...livro, preco: item.precoUnitario }, quantidade: item.quantidade };
  }

  async function executar(chamada: () => Promise<{ data: CarrinhoApi }>): Promise<string | null> {
    try {
      const { data } = await chamada();
      setCarrinho(data);
      return null;
    } catch (err) {
      return mensagemDeErro(err);
    }
  }

  async function recarregarCarrinho() {
    if (!clienteId) {
      setCarrinho(null);
      return;
    }
    await executar(() => api.get(`/Carrinho/${clienteId}`));
  }

  useEffect(() => {
    recarregarCarrinho();
  }, [clienteId]); // eslint-disable-line react-hooks/exhaustive-deps

  // Retorna null quando adicionou, ou a mensagem de erro quando a RN0031 impede
  async function adicionarAoCarrinho(livro: Livro, quantidade: number = 1): Promise<string | null> {
    if (!clienteId) return "Entre na sua conta para adicionar itens ao carrinho.";
    if (!Number.isInteger(quantidade) || quantidade < 1) {
      return "A quantidade deve ser de pelo menos 1.";
    }
    return executar(() => api.post(`/Carrinho/${clienteId}/itens`, { livroId: livro.id, quantidade }));
  }

  async function removerDoCarrinho(livroId: number) {
    if (!clienteId) return;
    await executar(() => api.delete(`/Carrinho/${clienteId}/itens/${livroId}`));
  }

  async function atualizarQuantidade(livroId: number, quantidade: number): Promise<string | null> {
    if (!clienteId) return null;
    return executar(() => api.put(`/Carrinho/${clienteId}/itens/${livroId}`, { quantidade }));
  }

  // RNF0042: adicionar novamente um item removido pelo prazo
  async function readicionar(livroId: number): Promise<string | null> {
    if (!clienteId) return null;
    return executar(() => api.post(`/Carrinho/${clienteId}/itens/${livroId}/readicionar`));
  }

  // Depois de uma compra aprovada o servidor já retirou os livros comprados do carrinho
  function limparCarrinho() {
    recarregarCarrinho();
  }

  const itens = (carrinho?.itens ?? []).filter((i) => !i.expirado).map(paraItem);
  const expirados = (carrinho?.itens ?? []).filter((i) => i.expirado).map(paraItem);

  function carrinhoVazio() {
    return itens.length === 0 && expirados.length === 0;
  }

  function obterTotalCarrinho() {
    return itens.reduce((total, item) => total + item.livro.preco * item.quantidade, 0);
  }

  function obterQuantidadeTotal() {
    return itens.reduce((total, item) => total + item.quantidade, 0);
  }

  return (
    <CarrinhoContext.Provider
      value={{
        itens,
        expirados,
        expiraEm: carrinho?.expiraEm ?? null,
        avisoAntesMinutos: carrinho?.avisoAntesMinutos ?? 5,
        tempoBloqueioMinutos: carrinho?.tempoBloqueioMinutos ?? 0,
        avisos: carrinho?.avisos ?? [],
        adicionarAoCarrinho, removerDoCarrinho, atualizarQuantidade, readicionar, recarregarCarrinho,
        limparCarrinho, carrinhoVazio, obterTotalCarrinho, obterQuantidadeTotal,
      }}
    >
      {children}
    </CarrinhoContext.Provider>
  );
}

export function useCarrinho() {
  const context = useContext(CarrinhoContext);
  if (!context) {
    throw new Error("useCarrinho precisa ser usado dentro de um CarrinhoProvider");
  }
  return context;
}
