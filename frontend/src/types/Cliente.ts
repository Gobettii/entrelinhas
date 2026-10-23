import type { Endereco } from "./Endereco";
import type { Cartao } from "./Cartao";

export interface Cliente {
  id: string;
  nome: string;
  email: string;
  telefone: string;
  cpf: string;
  senha: string;
  ativo: boolean;
  admin: boolean;
  genero: 'Masculino' | 'Feminino' | 'Outro';
  dataNascimento: string; // formato "AAAA-MM-DD"
  enderecos: Endereco[];
  cartoes: Cartao[];
}