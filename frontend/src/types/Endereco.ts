export interface Endereco {
  id: string;
  tag: string;
  logradouro: string;
  numero: string;
  bairro: string;
  cidade: string;
  estado: string;
  cep: string;
  observacao?: string;
  tipoEndereco:  'Entrega' | 'Cobranca';
  tipoLogradouro: 'Rua' | 'Avenida' | 'Travessa' | 'Alameda' | 'Praça' | 'Rodovia' | 'Estrada' | 'Viela' | 'Largo' | 'Parque' | 'Jardim' | 'Outros';
  tipoResidencia: 'Casa' | 'Apartamento' | 'Comercial' | 'Outros';
  complemento?: string;
}