import { createContext, useContext, useState, type ReactNode } from "react";
import type { Cliente } from "../types/Cliente";

interface SessaoContextType {
  usuarioAtual: Cliente | null;
  entrar: (cliente: Cliente) => void;
  sair: () => void;
}

const SessaoContext = createContext<SessaoContextType | null>(null);

export function SessaoProvider({ children }: { children: ReactNode }) {
  const [usuarioAtual, setUsuarioAtual] = useState<Cliente | null>(null);

  function entrar(cliente: Cliente) {
    setUsuarioAtual(cliente);
  }

  function sair() {
    setUsuarioAtual(null);
  }

  return (
    <SessaoContext.Provider value={{ usuarioAtual, entrar, sair }}>
      {children}
    </SessaoContext.Provider>
  );
}

export function useSessao() {
  const context = useContext(SessaoContext);
  if (!context) {
    throw new Error("useSessao precisa ser usado dentro de um SessaoProvider");
  }
  return context;
}