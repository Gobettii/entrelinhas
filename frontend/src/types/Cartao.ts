export interface Cartao {
  id: string;
  numero: string;
  nomeImpresso: string;
  bandeira: string;
  codigoSeguranca: string;
  dataValidade: string; // formato "AAAA-MM-DD"
  preferencial: boolean;
}