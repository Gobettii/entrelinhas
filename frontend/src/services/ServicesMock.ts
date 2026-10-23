export interface VendaMensal {
  mes: string;
  "Ficção": number;
  "Ficção Científica": number;
}

export const vendasMock: VendaMensal[] = [
  { mes: "Mar/2026", "Ficção": 1200, "Ficção Científica": 800 },
  { mes: "Abr/2026", "Ficção": 1500, "Ficção Científica": 950 },
  { mes: "Mai/2026", "Ficção": 900, "Ficção Científica": 1100 },
  { mes: "Jun/2026", "Ficção": 2000, "Ficção Científica": 1300 },
  { mes: "Jul/2026", "Ficção": 1700, "Ficção Científica": 1600 },
  { mes: "Ago/2026", "Ficção": 2400, "Ficção Científica": 1900 },
];

export const categoriasDisponiveis = ["Ficção", "Ficção Científica"] as const;