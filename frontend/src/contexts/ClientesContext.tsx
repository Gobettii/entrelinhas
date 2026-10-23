import { createContext, useContext, useState, useEffect, type ReactNode } from "react";
import axios from "axios";
import type { Cliente } from "../types/Cliente";
import type { Endereco } from "../types/Endereco";

const api = axios.create({
  baseURL: "http://localhost:5128/api",
});

// ---- Funções de conversão entre o formato do frontend e os DTOs da API ----

function paraClienteCreateDto(cliente: Cliente) {
  const digitos = cliente.telefone.replace(/\D/g, "");
  const telefoneDdd = digitos.slice(0, 2);
  const telefoneNumero = digitos.slice(2);

  return {
    nome: cliente.nome,
    genero: cliente.genero,
    dataNascimento: cliente.dataNascimento,
    cpf: cliente.cpf,
    email: cliente.email,
    senha: cliente.senha,
    confirmarSenha: cliente.senha,
    telefoneTipo: "Celular",
    telefoneDdd,
    telefoneNumero,
    enderecos: cliente.enderecos.map((e) => ({
      nome: e.tag,
      tipoEndereco: e.tipoEndereco,
      tipoLogradouro: e.tipoLogradouro,
      tipoDeResidencia: e.tipoResidencia,
      logradouro: e.logradouro,
      numero: e.numero,
      complemento: e.complemento ?? "",
      bairro: e.bairro,
      cidade: e.cidade,
      estado: e.estado,
      cep: e.cep,
      pais: "Brasil",
      observacao: e.observacao ?? "",
    })),
    cartoesCredito: cliente.cartoes.map((c) => ({
      numero: c.numero,
      nomeTitular: c.nomeImpresso,
      dataValidade: c.dataValidade,
      bandeira: c.bandeira,
      preferencial: c.preferencial,
      codigoSeguranca: c.codigoSeguranca,
    })),
  };
}

function paraClienteUpdateDto(cliente: Cliente) {
  const digitos = cliente.telefone.replace(/\D/g, "");
  const telefoneDdd = digitos.slice(0, 2);
  const telefoneNumero = digitos.slice(2);

  return {
    nome: cliente.nome,
    genero: cliente.genero,
    dataNascimento: cliente.dataNascimento,
    cpf: cliente.cpf,
    email: cliente.email,
    telefoneTipo: "Celular",
    telefoneDdd,
    telefoneNumero,
  };
}

// eslint-disable-next-line @typescript-eslint/no-explicit-any
function paraClienteFrontend(dto: any): Cliente {
  return {
    id: dto.id.toString(),
    nome: dto.nome,
    email: dto.email,
    telefone: `${dto.telefoneDdd}${dto.telefoneNumero}`,
    cpf: dto.cpf,
    senha: "",
    ativo: dto.ativo,
    admin: dto.email === "admin@entrelinhas.com", // temporário: só esse e-mail é admin
    genero: dto.genero,
    dataNascimento: dto.dataNascimento,
    // eslint-disable-next-line @typescript-eslint/no-explicit-any
    enderecos: dto.enderecos.map((e: any) => ({
      id: e.id.toString(),
      tag: e.nome,
      tipoEndereco: e.tipoEndereco,
      tipoLogradouro: e.tipoLogradouro,
      tipoResidencia: e.tipoDeResidencia,
      logradouro: e.logradouro,
      numero: e.numero,
      complemento: e.complemento,
      bairro: e.bairro,
      cidade: e.cidade,
      estado: e.estado,
      cep: e.cep,
      observacao: e.observacao,
      
    })),
    // eslint-disable-next-line @typescript-eslint/no-explicit-any
    cartoes: dto.cartoes.map((c: any) => ({
      id: c.id.toString(),
      numero: c.numero,
      nomeImpresso: c.nomeTitular,
      bandeira: c.bandeira,
      codigoSeguranca: "",
      dataValidade: c.dataValidade,
      preferencial: c.preferencial,
    })),
  };
}

// Extrai uma mensagem de erro legível de uma resposta de erro do axios.
// eslint-disable-next-line @typescript-eslint/no-explicit-any
function extrairMensagemErro(err: any): string {
  if (axios.isAxiosError(err) && typeof err.response?.data === "string") {
    return err.response.data;
  }
  return "Ocorreu um erro ao processar a solicitação.";
}

// ---- Context ----

interface ClientesContextType {
  clientes: Cliente[];
  carregando: boolean;
  cadastrarCliente: (cliente: Cliente) => Promise<Cliente>;
  atualizarCliente: (cliente: Cliente) => Promise<void>;
  inativarCliente: (id: string) => Promise<void>;
  ativarCliente: (id: string) => Promise<void>;
  adicionarEndereco: (clienteId: string, endereco: Omit<Endereco, "id">) => Promise<Endereco>;
  buscarCliente: (id: string) => Promise<Cliente>;
}

export const ClientesContext = createContext<ClientesContextType | null>(null);

export function ClientesProvider({ children }: { children: ReactNode }) {
  const [clientes, setClientes] = useState<Cliente[]>([]);
  const [carregando, setCarregando] = useState(true);

  async function carregarClientes() {
    setCarregando(true);
    try {
      const { data } = await api.get("/Clientes");
      // eslint-disable-next-line @typescript-eslint/no-explicit-any
      setClientes(data.map((dto: any) => paraClienteFrontend(dto)));
    } catch (err) {
      console.error("Erro ao carregar clientes:", err);
    } finally {
      setCarregando(false);
    }
  }

  useEffect(() => {
    carregarClientes();
  }, []);

  async function cadastrarCliente(novoCliente: Cliente): Promise<Cliente> {
    try {
      const { data } = await api.post("/Clientes", paraClienteCreateDto(novoCliente));
      const clienteCriado = paraClienteFrontend(data);
      setClientes((atuais) => [...atuais, clienteCriado]);
      return clienteCriado;
    } catch (err) {
      throw new Error(extrairMensagemErro(err));
    }
  }

  async function atualizarCliente(clienteAtualizado: Cliente): Promise<void> {
    try {
      await api.put(`/Clientes/${clienteAtualizado.id}`, paraClienteUpdateDto(clienteAtualizado));
      setClientes((atuais) =>
        atuais.map((c) => (c.id === clienteAtualizado.id ? clienteAtualizado : c))
      );
    } catch (err) {
      throw new Error(extrairMensagemErro(err));
    }
  }

  async function inativarCliente(id: string): Promise<void> {
    try {
      await api.patch(`/Clientes/${id}/inativar`);
      setClientes((atuais) => atuais.map((c) => (c.id === id ? { ...c, ativo: false } : c)));
    } catch (err) {
      throw new Error(extrairMensagemErro(err));
    }
  }

  async function ativarCliente(id: string): Promise<void> {
    try {
      await api.patch(`/Clientes/${id}/reativar`);
      setClientes((atuais) => atuais.map((c) => (c.id === id ? { ...c, ativo: true } : c)));
    } catch (err) {
      throw new Error(extrairMensagemErro(err));
    }
  }

  async function adicionarEndereco(clienteId: string, endereco: Omit<Endereco, "id">): Promise<Endereco> {
  try {
    const { data } = await api.post(`/Clientes/${clienteId}/enderecos`, {
      nome: endereco.tag,
      tipoEndereco: endereco.tipoEndereco,
      tipoLogradouro: endereco.tipoLogradouro,
      tipoDeResidencia: endereco.tipoResidencia,
      logradouro: endereco.logradouro,
      numero: endereco.numero,
      complemento: endereco.complemento ?? "",
      bairro: endereco.bairro,
      cidade: endereco.cidade,
      estado: endereco.estado,
      cep: endereco.cep,
      pais: "Brasil",
      observacao: endereco.observacao ?? "",
    });

    const enderecoCriado: Endereco = {
      id: data.id.toString(),
      tag: data.nome,
      tipoEndereco: data.tipoEndereco,
      tipoLogradouro: data.tipoLogradouro,
      tipoResidencia: data.tipoDeResidencia,
      logradouro: data.logradouro,
      numero: data.numero,
      complemento: data.complemento,
      bairro: data.bairro,
      cidade: data.cidade,
      estado: data.estado,
      cep: data.cep,
      observacao: data.observacao,
    };

    setClientes((atuais) =>
      atuais.map((c) =>
        c.id === clienteId ? { ...c, enderecos: [...c.enderecos, enderecoCriado] } : c
      )
    );

    return enderecoCriado;
  } catch (err) {
    throw new Error(extrairMensagemErro(err));
  }
}
  async function buscarCliente(id: string): Promise<Cliente> {
    try {
      const { data } = await api.get(`/Clientes/${id}`);
      const cliente = paraClienteFrontend(data);
      setClientes((atuais) => atuais.map((c) => (c.id === id ? cliente : c)));
      return cliente;
    } catch (err) {
      throw new Error(extrairMensagemErro(err));
    }
  }
  return (
    <ClientesContext.Provider
      value={{
        clientes,
        carregando,
        cadastrarCliente,
        atualizarCliente,
        inativarCliente,
        ativarCliente,
        adicionarEndereco,
        buscarCliente
      }}
    >
      {children}
    </ClientesContext.Provider>
  );
}

export function useClientes() {
  const context = useContext(ClientesContext);
  if (!context) {
    throw new Error("useClientes precisa ser usado dentro de um ClientesProvider");
  }
  return context;
}