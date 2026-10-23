export interface Cupom {
  codigo: string;
  tipo: "troca" | "promocional";
  valor: number;
  clienteId?: string;
  visualizado?: boolean;
}