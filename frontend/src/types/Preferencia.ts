// RNF0044 (IA): espelha DTOs/PreferenciaDtos.cs e SugestaoPreferenciaDto (tipo e origem como texto)

export type TipoPreferencia = "Categoria" | "Autor";
export type OrigemPreferencia = "Perfil" | "Conversa";

export const LIMITE_PREFERENCIAS_POR_TIPO = 5;

export interface Preferencia {
  id: number;
  tipo: TipoPreferencia;
  valor: string;
  origem: OrigemPreferencia;
}

export interface OpcoesPreferencia {
  categorias: string[];
  autores: string[];
}

// Sugerida pelo chat; só vira preferência quando o cliente confirma
export interface SugestaoPreferencia {
  tipo: TipoPreferencia;
  valor: string;
}
