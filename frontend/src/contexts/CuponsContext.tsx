import { createContext, useContext, useState, type ReactNode } from "react";
import type { Cupom } from "../types/Cupom";
import { cuponsMock as cuponsIniciais } from "../services/CuponsMock";

interface CuponsContextType {
  cupons: Cupom[];
  adicionarCupom: (cupom: Cupom) => void;
  marcarComoVisualizado: (codigo: string) => void;
}

const CuponsContext = createContext<CuponsContextType | null>(null);

export function CuponsProvider({ children }: { children: ReactNode }) {
  const [cupons, setCupons] = useState<Cupom[]>(cuponsIniciais);

  function adicionarCupom(cupom: Cupom) {
    setCupons((atual) => [...atual, cupom]);
  }

  function marcarComoVisualizado(codigo: string) {
    setCupons((atual) => atual.map((c) => (c.codigo === codigo ? { ...c, visualizado: true } : c)));
  }

  return (
    <CuponsContext.Provider value={{ cupons, adicionarCupom, marcarComoVisualizado }}>
      {children}
    </CuponsContext.Provider>
  );
}

export function useCupons() {
  const context = useContext(CuponsContext);
  if (!context) {
    throw new Error("useCupons precisa ser usado dentro de um CuponsProvider");
  }
  return context;
}