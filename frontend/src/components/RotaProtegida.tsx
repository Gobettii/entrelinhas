import { type ReactNode } from "react";
import { Navigate } from "react-router-dom";
import { useSessao } from "../contexts/SessaoContext";

export default function RotaProtegida({ children }: { children: ReactNode }) {
  const { usuarioAtual } = useSessao();

  if (!usuarioAtual) {
    return <Navigate to="/entrar" replace />;
  }

  return <>{children}</>;
}