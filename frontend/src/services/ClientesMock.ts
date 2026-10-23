import type { Cliente } from "../types/Cliente";

export const clientesMock: Cliente[] = [
  {
    id: "1", nome: "João", email: "joao@example.com", telefone: "123456789",
    cpf: "12345678901", senha: "senha123", ativo: true, admin: false,
    enderecos: [
      { id: "e1", tag: "Casa", logradouro: "Rua das Flores", numero: "100", bairro: "Centro", cidade: "São Paulo", estado: "SP", cep: "01000-000" },
      { id: "e2", tag: "Trabalho", logradouro: "Av. Paulista", numero: "1000", bairro: "Bela Vista", cidade: "São Paulo", estado: "SP", cep: "01310-000" },
    ],
    cartoes: [
      { id: "c1", numero: "**** 1234", nomeImpresso: "JOAO SILVA", bandeira: "Visa", codigoSeguranca: "***" },
    ],
  },
  {
    id: "2", nome: "Maria", email: "maria@example.com", telefone: "987654321",
    cpf: "09876543210", senha: "senha456", ativo: true, admin: false,
    enderecos: [
      { id: "e3", tag: "Casa", logradouro: "Av. Brasil", numero: "500", bairro: "Jardim", cidade: "Campinas", estado: "SP", cep: "13000-000" },
    ],
    cartoes: [
      { id: "c2", numero: "**** 5678", nomeImpresso: "MARIA SOUZA", bandeira: "Mastercard", codigoSeguranca: "***" },
    ],
  },
  {
    id: "3", nome: "Admin", email: "admin@entrelinhas.com", telefone: "000000000",
    cpf: "00000000000", senha: "admin123", ativo: true, admin: true,
    enderecos: [], cartoes: [],
  },
];