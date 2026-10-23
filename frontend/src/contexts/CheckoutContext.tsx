import { createContext, useContext, useState, type ReactNode } from "react";

export interface NovoEnderecoCheckout {
  tag: string;
  tipoResidencia: string;
  tipoLogradouro: string;
  logradouro: string;
  numero: string;
  complemento: string;
  bairro: string;
  cep: string;
  cidade: string;
  estado: string;
  pais: string;
  observacao: string;
}

export interface PedidoConfirmado {
  id: number;
  status: string;
  dataCriacao: string;
  subtotal: number;
  frete: number;
  total: number;
  enderecoEntrega: string;
  itens: { livroId: number; titulo: string; quantidade: number; precoUnitario: number }[];
  pagamentos: { tipo: string; valor: number; descricao: string }[];
  cupomTrocaGerado: { codigo: string; valor: number } | null;
  historico: { status: string; dataHora: string; observacao: string }[];
}

interface CheckoutContextType {
  enderecoSelecionadoId: string | null;
  novoEndereco: NovoEnderecoCheckout | null;
  incorporarEndereco: boolean;
  ultimoPedido: PedidoConfirmado | null;
  selecionarEndereco: (id: string) => void;
  definirNovoEndereco: (endereco: NovoEnderecoCheckout, incorporar: boolean) => void;
  registrarPedido: (pedido: PedidoConfirmado) => void;
}

const CheckoutContext = createContext<CheckoutContextType | null>(null);

export function CheckoutProvider({ children }: { children: ReactNode }) {
  const [enderecoSelecionadoId, setEnderecoSelecionadoId] = useState<string | null>(null);
  const [novoEndereco, setNovoEndereco] = useState<NovoEnderecoCheckout | null>(null);
  const [incorporarEndereco, setIncorporarEndereco] = useState(false);
  const [ultimoPedido, setUltimoPedido] = useState<PedidoConfirmado | null>(null);

  // Escolher um endereço já cadastrado descarta o "novo endereço" em edição
  function selecionarEndereco(id: string) {
    setEnderecoSelecionadoId(id);
    setNovoEndereco(null);
    setIncorporarEndereco(false);
  }

  function definirNovoEndereco(endereco: NovoEnderecoCheckout, incorporar: boolean) {
    setNovoEndereco(endereco);
    setIncorporarEndereco(incorporar);
    setEnderecoSelecionadoId(null);
  }

  function registrarPedido(pedido: PedidoConfirmado) {
    setUltimoPedido(pedido);
    setEnderecoSelecionadoId(null);
    setNovoEndereco(null);
    setIncorporarEndereco(false);
  }

  return (
    <CheckoutContext.Provider
      value={{
        enderecoSelecionadoId, novoEndereco, incorporarEndereco, ultimoPedido,
        selecionarEndereco, definirNovoEndereco, registrarPedido,
      }}
    >
      {children}
    </CheckoutContext.Provider>
  );
}

export function useCheckout() {
  const context = useContext(CheckoutContext);
  if (!context) {
    throw new Error("useCheckout precisa ser usado dentro de um CheckoutProvider");
  }
  return context;
}