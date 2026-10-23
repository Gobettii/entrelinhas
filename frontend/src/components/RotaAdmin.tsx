import { type ReactNode } from "react";
import { Navigate } from "react-router-dom";
import { useSessao } from "../contexts/SessaoContext";

export default function RotaAdmin({ children }: { children: ReactNode }) {
  const { usuarioAtual } = useSessao();

  if (!usuarioAtual || !usuarioAtual.admin) {
    return <Navigate to="/" replace />;
  }

  return <>{children}</>;
}