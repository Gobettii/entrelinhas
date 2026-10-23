// CT036 - Compra paga com vários meios de pagamento: cupom de troca + cupom promocional + dois cartões
// RF0036, RF0037, RF0038 | RN0033, RN0034, RN0035
//
// Compra de R$ 94,00 (subtotal R$ 78,00 + frete R$ 16,00):
//   cupom de troca R$ 30,00 + cupom promocional R$ 20,00 = R$ 50,00 em cupons
//   restante R$ 44,00 em dois cartões, R$ 22,00 em cada (acima do mínimo de R$ 10,00 por cartão)
// Os cupons somam menos que a compra, então não deve ser gerado cupom de troca.

export {}; // torna o arquivo um módulo, para não colidir com as declarações de outros specs

const API = "http://localhost:5128/api";
const APP = "http://localhost:5173";

interface Livro {
  id: number;
  titulo: string;
  precoVenda: number;
  quantidadeEstoque: number;
}

interface Cliente {
  id: number;
  nome: string;
  enderecos: { id: number; tipoEndereco: string }[];
  cartoes: { id: number; bandeira: string }[];
}

// ---------- Preparação de dados (via API) ----------

// A compra aprovada baixa o estoque (RN0028): repõe até a quantidade pedida,
// para o teste não depender do que execuções anteriores consumiram.
function reporEstoque(livro: Livro, custo: number, quantidade: number) {
  const falta = quantidade - livro.quantidadeEstoque;
  if (falta <= 0) {
    return cy.wrap(livro);
  }
  return cy
    .request("POST", `${API}/Livros/${livro.id}/estoque`, {
      quantidade: falta,
      valorCusto: custo,
      fornecedor: "Fornecedor Cypress",
      dataEntrada: "2026-10-04",
    })
    .then((entrada) => entrada.body as Livro);
}

// Reaproveita o livro se já existir (pelo título); senão cadastra e dá entrada em estoque.
function obterOuCriarLivro(titulo: string, custo: number, quantidade: number) {
  return cy.request("GET", `${API}/Livros`).then((lista) => {
    const existente = (lista.body as Livro[]).find((l) => l.titulo === titulo);
    if (existente) {
      return reporEstoque(existente, custo, quantidade);
    }
    return cy
      .request("POST", `${API}/Livros`, {
        autor: "Autor Cypress",
        categoria: "Teste",
        ano: 2024,
        titulo,
        editora: "Editora Cypress",
        edicao: "1",
        isbn: `978${Date.now()}`.slice(0, 13),
        numeroPaginas: 200,
        sinopse: `Livro de teste: ${titulo}`,
        altura: 21,
        largura: 14,
        peso: 0.4,
        profundidade: 2,
        grupoPrecificacaoId: 1,
        codigoBarras: `789${Date.now()}`.slice(0, 13),
      })
      .then((criado) =>
        cy
          .request("POST", `${API}/Livros/${criado.body.id}/estoque`, {
            quantidade,
            valorCusto: custo,
            fornecedor: "Fornecedor Cypress",
            dataEntrada: "2026-10-04",
          })
          .then((entrada) => entrada.body as Livro)
      );
  });
}

// Cliente com endereço de cobrança, endereço de entrega (CEP 01310-000) e dois cartões.
function criarCliente(rotulo: string) {
  const sufixo = Date.now();
  return cy
    .request("POST", `${API}/Clientes`, {
      nome: `Comprador ${rotulo} ${sufixo}`,
      genero: "Masculino",
      dataNascimento: "1990-01-01",
      cpf: `${sufixo}${Math.floor(Math.random() * 10)}`.slice(-11),
      email: `comprador.${rotulo}.${sufixo}@teste.com`,
      senha: "Senha@123",
      confirmarSenha: "Senha@123",
      telefoneTipo: "Celular",
      telefoneDdd: "11",
      telefoneNumero: "988887777",
      enderecos: [
        {
          nome: "Casa", tipoEndereco: "Cobranca", tipoLogradouro: "Rua", tipoDeResidencia: "Casa",
          logradouro: "Rua Teste", numero: "100", complemento: "", bairro: "Centro",
          cidade: "Sao Paulo", estado: "SP", cep: "01000-000", pais: "Brasil", observacao: "",
        },
        {
          nome: "Trabalho", tipoEndereco: "Entrega", tipoLogradouro: "Avenida", tipoDeResidencia: "Comercial",
          logradouro: "Brigadeiro", numero: "200", complemento: "", bairro: "Bela Vista",
          cidade: "Sao Paulo", estado: "SP", cep: "01310-000", pais: "Brasil", observacao: "",
        },
      ],
      cartoesCredito: [
        { numero: "4111111111111111", nomeTitular: "Titular Visa", dataValidade: "2030-12-31", bandeira: "Visa", preferencial: true, codigoSeguranca: "123" },
        { numero: "5555555555554444", nomeTitular: "Titular Master", dataValidade: "2030-12-31", bandeira: "Mastercard", preferencial: false, codigoSeguranca: "321" },
      ],
    })
    .then((resposta) => resposta.body as Cliente);
}

function criarCupom(codigo: string, tipo: "Troca" | "Promocional", valor: number, clienteId?: number) {
  return cy.request("POST", `${API}/Cupons`, { codigo, tipo, valor, clienteId });
}

// ---------- Ações de interface ----------

// A sessão vive só em memória: depois do login só se navega por links (nunca cy.visit).
function entrarComo(cliente: Cliente) {
  cy.visit(`${APP}/entrar`);
  cy.contains(cliente.nome)
    .parents(".MuiCard-root")
    .within(() => {
      cy.contains("Entrar").click();
    });
}

function adicionarLivro(livro: Livro, quantidade: number) {
  cy.get('[data-testid="link-nav-catalogo"]').click();
  cy.get(`[data-testid="card-livro-${livro.id}"]`).click();
  cy.get('[data-testid="input-quantidade-livro"]').clear().type(String(quantidade));
  cy.get('[data-testid="botao-adicionar-carrinho"]').click();
  cy.contains("adicionado ao carrinho").should("be.visible");
}

function aplicarCupom(codigo: string) {
  cy.get('[data-testid="input-codigo-cupom"]').type(codigo);
  cy.get('[data-testid="botao-aplicar-cupom"]').click();
  cy.get(`[data-testid="cupom-aplicado-${codigo}"]`).should("exist");
}

// RF0038 / RN0037 / RN0038 - o pedido finalizado é validado pela operadora e fica APROVADO
function confirmarEVerificarStatus() {
  cy.get('[data-testid="botao-confirmar-pedido"]').click();
  cy.get('[data-testid="confirmacao-pedido"]').should("be.visible");
  cy.get('[data-testid="pedido-status"]').should("contain", "APROVADA");

  cy.get('[data-testid="pedido-numero"]').invoke("text").then((texto) => {
    const id = texto.replace(/\D/g, "");
    cy.request("GET", `${API}/Pedidos/${id}`).its("body.status").should("equal", "APROVADA");
  });
}

// ======================================================================
describe("Compra com vários meios de pagamento", () => {
  it("CT036 - cupom de troca + cupom promocional + dois cartões na mesma compra", () => {
    obterOuCriarLivro("Livro Cypress A", 40, 50).then((livroA) => {
      obterOuCriarLivro("Livro Cypress B", 20, 50).then((livroB) => {
        criarCliente("multi").then((cliente) => {
          const sufixo = Date.now();
          const troca = `CYMTROCA${sufixo}`;
          const promo = `CYMPROMO${sufixo}`;
          criarCupom(troca, "Troca", 30, cliente.id);
          criarCupom(promo, "Promocional", 20);

          // Carrinho: Livro A (R$ 52,00) + Livro B (R$ 26,00) = R$ 78,00
          entrarComo(cliente);
          adicionarLivro(livroA, 1);
          adicionarLivro(livroB, 1);

          // Endereço de entrega e frete (RF0034, RF0035)
          cy.get('[data-testid="link-nav-carrinho"]').click();
          cy.get('[data-testid="botao-ir-para-endereco"]').click();
          const entrega = cliente.enderecos.find((e) => e.tipoEndereco === "Entrega")!;
          cy.get(`[data-testid="radio-endereco-${entrega.id}"]`).click();
          cy.get('[data-testid="botao-continuar-pagamento"]').click();
          cy.get('[data-testid="resumo-frete"]').should("contain", "R$ 16.00");
          cy.get('[data-testid="resumo-total"]').should("contain", "R$ 94.00");

          // Cupom de troca + cupom promocional (RF0037, RN0033: apenas um promocional)
          aplicarCupom(troca);
          aplicarCupom(promo);
          cy.get('[data-testid="resumo-cupons"]').should("contain", "R$ 50.00");
          cy.get('[data-testid="resumo-cartao"]').should("contain", "R$ 44.00");
          cy.get('[data-testid="aviso-cupom-troca"]').should("not.exist"); // cupons não superam a compra

          // Restante em dois cartões, R$ 22,00 em cada (RN0034: mínimo de R$ 10,00 por cartão)
          const [visa, master] = cliente.cartoes;
          cy.get(`[data-testid="checkbox-cartao-${visa.id}"]`).click();
          cy.get(`[data-testid="checkbox-cartao-${master.id}"]`).click();
          cy.get(`[data-testid="input-valor-cartao-${visa.id}"]`).type("22");
          cy.get(`[data-testid="input-valor-cartao-${master.id}"]`).type("22");
          cy.get('[data-testid="aviso-alocacao"]').should("contain", "fecham");

          // Finalização (RF0038) e conferência dos quatro pagamentos
          confirmarEVerificarStatus();
          cy.get('[data-testid="pedido-total"]').should("contain", "R$ 94.00");
          cy.get('[data-testid^="pedido-pagamento-"]').should("have.length", 4).then(($itens) => {
            const texto = $itens.text();
            expect(texto).to.contain(`Cupom ${troca}`);
            expect(texto).to.contain(`Cupom ${promo}`);
            expect(texto).to.contain("Visa final 1111");
            expect(texto).to.contain("Mastercard final 4444");
          });
        });
      });
    });
  });
});