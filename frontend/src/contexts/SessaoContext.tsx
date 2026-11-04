import { createContext, useContext, useState, type ReactNode } from "react";
import type { Cliente } from "../types/Cliente";
import { api } from "../services/api";

interface SessaoContextType {
  usuarioAtual: Cliente | null;
  entrar: (cliente: Cliente) => void;
  sair: () => void;
}

const SessaoContext = createContext<SessaoContextType | null>(null);

// Sem login real, o perfil de administrador segue no cabeçalho X-Perfil (RF0055).
// Não é segurança real: serve só para a API distinguir as telas do administrador (decisão declarada).
function definirPerfilDaApi(cliente: Cliente | null) {
  if (cliente?.admin) {
    api.defaults.headers.common["X-Perfil"] = "admin";
  } else {
    delete api.defaults.headers.common["X-Perfil"];
  }
}

export function SessaoProvider({ children }: { children: ReactNode }) {
  const [usuarioAtual, setUsuarioAtual] = useState<Cliente | null>(null);

  function entrar(cliente: Cliente) {
    definirPerfilDaApi(cliente);
    setUsuarioAtual(cliente);
  }

  function sair() {
    definirPerfilDaApi(null);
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