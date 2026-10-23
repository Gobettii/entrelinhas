import { createContext, useContext, useState, type ReactNode } from "react";
import type { CarrinhoItem } from "../types/Carrinho";
import type { Endereco } from "../types/Endereco";
import { statusAnterior, type Pedido, type StatusPedido } from "../types/Pedido";
import type { Cupom } from "../types/Cupom";

interface PedidosContextType {
  pedidos: Pedido[];
  criarPedido: (clienteId: string, itens: CarrinhoItem[], endereco: Endereco, total: number, cartoesUsados: string[], cuponsAplicados: Cupom[], parcelas: number) => void;
  cancelarPedido: (id: string) => void;
  alterarStatus: (id: string, novoStatus: StatusPedido) => void;
  reverterStatus: (id: string) => void;
  solicitarTroca: (id: string, motivo: string, itemLivroId: number, quantidade: number) => void;
  informarDespacho: (id: string) => void;
  confirmarRecebimento: (id: string) => void;
  confirmarRecebimentoTroca: (id: string, voltaEstoque: boolean) => void;
}

const PedidosContext = createContext<PedidosContextType | null>(null);

export function PedidosProvider({ children }: { children: ReactNode }) {
  const [pedidos, setPedidos] = useState<Pedido[]>([]);

  function criarPedido(clienteId: string, itens: CarrinhoItem[], endereco: Endereco, total: number, cartoesUsados: string[], cuponsAplicados: Cupom[], parcelas: number) {
    const novoPedido: Pedido = {
      id: `p${Date.now()}`,
      clienteId, itens, endereco, total, cartoesUsados, cuponsAplicados, parcelas,
      status: "EM_ABERTO",
      dataCriacao: new Date().toLocaleDateString("pt-BR"),
      recebimentoConfirmado: false,
    };
    setPedidos((atual) => [...atual, novoPedido]);
  }

  function atualizarPedido(id: string, mudancas: Partial<Pedido>) {
    setPedidos((atual) => atual.map((p) => (p.id === id ? { ...p, ...mudancas } : p)));
  }

  function cancelarPedido(id: string) {
    atualizarPedido(id, { status: "CANCELADO" });
  }

  function alterarStatus(id: string, novoStatus: StatusPedido) {
    atualizarPedido(id, { status: novoStatus });
  }

  function solicitarTroca(id: string, motivo: string, itemLivroId: number, quantidade: number) {
    atualizarPedido(id, {
      status: "TROCA_SOLICITADA",
      motivoTroca: motivo,
      itemTrocaId: itemLivroId,
      itemTrocaQuantidade: quantidade,
    });
  }

  function reverterStatus(id: string) {
    const pedido = pedidos.find((p) => p.id === id);
    if (!pedido) return;
    const anterior = statusAnterior[pedido.status];
    if (anterior) {
      atualizarPedido(id, { status: anterior });
    }
  }

  function informarDespacho(id: string) {
    atualizarPedido(id, { status: "ITEM_ENVIADO" });
  }

  function confirmarRecebimento(id: string) {
    atualizarPedido(id, { recebimentoConfirmado: true });
  }

  function confirmarRecebimentoTroca(id: string, voltaEstoque: boolean) {
    atualizarPedido(id, { status: "ITEM_RECEBIDO", itemVoltouEstoque: voltaEstoque });
  }

  return (
    <PedidosContext.Provider
      value={{
        pedidos, criarPedido, cancelarPedido, alterarStatus, solicitarTroca,
        informarDespacho, confirmarRecebimento, reverterStatus, confirmarRecebimentoTroca,
      }}
    >
      {children}
    </PedidosContext.Provider>
  );
}

export function usePedidos() {
  const context = useContext(PedidosContext);
  if (!context) {
    throw new Error("usePedidos precisa ser usado dentro de um PedidosProvider");
  }
  return context;
}