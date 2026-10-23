import { createContext, useContext, useState, type ReactNode } from "react";
import type { CarrinhoItem } from "../types/Carrinho";
import type { Livro } from "../types/Livro";

interface CarrinhoContextType {
  itens: CarrinhoItem[];
  adicionarAoCarrinho: (livro: Livro, quantidade?: number) => string | null;
  removerDoCarrinho: (livroId: number) => void;
  atualizarQuantidade: (livroId: number, quantidade: number) => string | null;
  limparCarrinho: () => void;
  carrinhoVazio: () => boolean;
  obterTotalCarrinho: () => number;
  obterQuantidadeTotal: () => number;
}

const CarrinhoContext = createContext<CarrinhoContextType | null>(null);

// RN0031 - não permite item indisponível nem quantidade acima do estoque
function validarEstoque(livro: Livro, quantidadeDesejada: number): string | null {
  const disponivel = livro.estoque ?? 0;
  if (disponivel <= 0) {
    return `O livro "${livro.titulo}" não está disponível em estoque.`;
  }
  if (quantidadeDesejada > disponivel) {
    return `Quantidade acima do estoque disponível (${disponivel}) para "${livro.titulo}".`;
  }
  return null;
}

export function CarrinhoProvider({ children }: { children: ReactNode }) {
  const [itens, setItens] = useState<CarrinhoItem[]>([]);

  // Retorna null quando adicionou, ou a mensagem de erro quando a RN0031 impede
  function adicionarAoCarrinho(livro: Livro, quantidade: number = 1): string | null {
    if (!Number.isInteger(quantidade) || quantidade < 1) {
      return "A quantidade deve ser de pelo menos 1.";
    }

    const jaExiste = itens.find((item) => item.livro.id === livro.id);
    const quantidadeFinal = (jaExiste?.quantidade ?? 0) + quantidade;

    const erro = validarEstoque(livro, quantidadeFinal);
    if (erro) return erro;

    if (jaExiste) {
      setItens(
        itens.map((item) =>
          item.livro.id === livro.id ? { ...item, quantidade: quantidadeFinal } : item
        )
      );
    } else {
      setItens([...itens, { livro, quantidade }]);
    }
    return null;
  }

  function removerDoCarrinho(livroId: number) {
    setItens(itens.filter((item) => item.livro.id !== livroId));
  }

  function atualizarQuantidade(livroId: number, quantidade: number): string | null {
    const item = itens.find((i) => i.livro.id === livroId);
    if (!item) return null;

    if (quantidade <= 0) {
      removerDoCarrinho(livroId);
      return null;
    }

    const erro = validarEstoque(item.livro, quantidade);
    if (erro) return erro;

    setItens(itens.map((i) => (i.livro.id === livroId ? { ...i, quantidade } : i)));
    return null;
  }

  function limparCarrinho() {
    setItens([]);
  }

  function carrinhoVazio() {
    return itens.length === 0;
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
        itens, adicionarAoCarrinho, removerDoCarrinho, atualizarQuantidade,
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