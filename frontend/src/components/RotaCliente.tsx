import { type ReactNode } from "react";
import { Navigate } from "react-router-dom";
import { useSessao } from "../contexts/SessaoContext";

// Telas só do perfil cliente (ex.: chat de recomendação, RNF0044): o administrador é redirecionado
export default function RotaCliente({ children }: { children: ReactNode }) {
  const { usuarioAtual } = useSessao();

  if (!usuarioAtual) {
    return <Navigate to="/entrar" replace />;
  }

  if (usuarioAtual.admin) {
    return <Navigate to="/admin/pedidos" replace />;
  }

  return <>{children}</>;
}
