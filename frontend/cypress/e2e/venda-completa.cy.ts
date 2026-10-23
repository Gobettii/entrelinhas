// CT035 - Fluxo completo de venda, do cadastro do cliente à finalização da compra
// RF0021, RN0021, RN0022 | RF0031, RF0032, RN0031 | RF0033 | RF0034 | RF0035
// RF0036, RF0037, RN0033, RN0035 | RF0038
//
// Um único cenário contínuo, sem atalhos entre as etapas:
//   cadastro (interface) -> entrar -> carrinho -> endereço/frete -> cupom + cartão -> confirmar -> conferir pela API.
// Só o catálogo (livros e estoque) e o cupom são preparados pela API, como nos demais testes.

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

function criarCupom(codigo: string, tipo: "Troca" | "Promocional", valor: number, clienteId?: number) {
  return cy.request("POST", `${API}/Cupons`, { codigo, tipo, valor, clienteId });
}

// ---------- Ações de interface ----------

// Mesmo preenchimento do teste de cadastro (RF0021)
function preencherDadosPessoais(nome: string, email: string, cpf: string) {
  cy.get('[data-testid="input-nome"]').type(nome);
  cy.get('[data-testid="input-email"]').type(email);
  cy.get('[data-testid="input-telefone"]').type("11988887777");
  cy.get('[data-testid="input-cpf"]').type(cpf);
  cy.get('[data-testid="input-senha"]').type("Senha@123");
  cy.get('[data-testid="input-data-nascimento"]').type("2000-05-15");
}

function preencherEndereco(index: number, tipo: "Cobranca" | "Entrega") {
  cy.get('[data-testid="botao-adicionar-endereco"]').click();
  cy.get(`[data-testid="input-endereco-tag-${index}"]`).type("Endereco Teste");
  if (tipo === "Entrega") {
    cy.get(`[data-testid="select-endereco-tipo-${index}"]`).click();
    cy.contains("li", "Entrega").click();
  }
  cy.get(`[data-testid="input-endereco-logradouro-${index}"]`).type("Rua Teste");
  cy.get(`[data-testid="input-endereco-numero-${index}"]`).type("100");
  cy.get(`[data-testid="input-endereco-bairro-${index}"]`).type("Centro");
  cy.get(`[data-testid="input-endereco-cidade-${index}"]`).type("Sao Paulo");
  cy.get(`[data-testid="input-endereco-estado-${index}"]`).type("SP");
  cy.get(`[data-testid="input-endereco-cep-${index}"]`).type("01000-000");
}

function preencherCartao(index: number, bandeira: string, preferencial: boolean) {
  cy.get('[data-testid="botao-adicionar-cartao"]').click();
  cy.get(`[data-testid="input-cartao-numero-${index}"]`).type("4111111111111111");
  cy.get(`[data-testid="input-cartao-cvv-${index}"]`).type("123");
  cy.get(`[data-testid="input-cartao-nome-${index}"]`).type("Titular Teste");
  cy.get(`[data-testid="input-cartao-bandeira-${index}"]`).type(bandeira);
  cy.get(`[data-testid="input-cartao-validade-${index}"]`).type("2028-12-31");
  if (preferencial) {
    cy.get(`[data-testid="checkbox-cartao-preferencial-${index}"]`).click();
  }
}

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
describe("Venda completa - do cadastro do cliente à finalização da compra", () => {
  it("CT035 - cliente se cadastra, monta o carrinho, usa cupom e cartão e finaliza o pedido", () => {
    const sufixo = Date.now();
    const nome = `Venda Completa ${sufixo}`;
    const email = `venda.completa.${sufixo}@teste.com`;
    const cpf = `${sufixo}`.slice(-11);
    const codigoCupom = `CYVENDA${sufixo}`;

    // Catálogo e cupom preparados pela API
    obterOuCriarLivro("Livro Cypress A", 40, 50).then((livroA) => {
      obterOuCriarLivro("Livro Cypress B", 20, 50).then((livroB) => {
        criarCupom(codigoCupom, "Promocional", 20);

        // 1) Cadastro do cliente pela interface (RF0021, RN0021, RN0022)
        cy.visit(`${APP}/cadastro-cliente`);
        preencherDadosPessoais(nome, email, cpf);
        preencherEndereco(0, "Cobranca");
        preencherEndereco(1, "Entrega");
        preencherCartao(0, "Visa", true);
        cy.get('[data-testid="botao-submit-cliente"]').click();
        cy.contains("Cadastro realizado").should("be.visible");

        // Dados do cliente criado (ids dos endereços e do cartão), obtidos pela API
        cy.request("GET", `${API}/Clientes`).then((lista) => {
          const corpo = lista.body;
          const itens: Cliente[] = Array.isArray(corpo) ? corpo : corpo.itens ?? corpo.items ?? corpo.data ?? [];
          // procura pelo e-mail (único) no objeto inteiro, qualquer que seja o nome do campo
          const encontrado = itens.find((c) => JSON.stringify(c).includes(email));
          expect(encontrado, "cliente cadastrado pela interface").to.exist;

          cy.request("GET", `${API}/Clientes/${encontrado!.id}`).then((resposta) => {
            const cliente = resposta.body as Cliente;
            const entrega = cliente.enderecos.find((e) => e.tipoEndereco === "Entrega")!;
            expect(entrega, "endereço de entrega").to.exist;
            expect(cliente.cartoes, "cartão do cliente").to.have.length(1);

            // 2) Entrar como o cliente recém-cadastrado
            entrarComo(cliente);

            // 3) Carrinho: adicionar, alterar quantidade e conferir total (RF0031, RF0032)
            adicionarLivro(livroA, 2);
            adicionarLivro(livroB, 1);
            cy.get('[data-testid="link-nav-carrinho"]').click();
            cy.get('[data-testid="total-carrinho"]').should("contain", "R$ 130.00");

            cy.get(`[data-testid="botao-diminuir-${livroA.id}"]`).click();
            cy.get(`[data-testid="quantidade-item-${livroA.id}"]`).should("have.text", "1");
            cy.get('[data-testid="total-carrinho"]').should("contain", "R$ 78.00");

            // 4) Endereço de entrega e frete (RF0033, RF0034, RF0035)
            cy.get('[data-testid="botao-ir-para-endereco"]').click();
            cy.get(`[data-testid="radio-endereco-${entrega.id}"]`).click();
            cy.get('[data-testid="botao-continuar-pagamento"]').click();
            cy.get('[data-testid="resumo-frete"]').should("contain", "R$ 16.00");
            cy.get('[data-testid="resumo-subtotal"]').should("contain", "R$ 78.00");
            cy.get('[data-testid="resumo-total"]').should("contain", "R$ 94.00");

            // 5) Pagamento: 1 cupom promocional + cartão (RF0036, RF0037, RN0033, RN0035)
            aplicarCupom(codigoCupom);
            cy.get('[data-testid="resumo-cupons"]').should("contain", "R$ 20.00");
            cy.get('[data-testid="resumo-cartao"]').should("contain", "R$ 74.00");
            cy.get(`[data-testid="checkbox-cartao-${cliente.cartoes[0].id}"]`).click();

            // 6) Finalização (RF0038) e conferência do pedido
            confirmarEVerificarStatus();
            cy.get('[data-testid="pedido-total"]').should("contain", "R$ 94.00");
            cy.get('[data-testid="pedido-pagamento-0"]').should("contain", `Cupom ${codigoCupom}`).and("contain", "R$ 20.00");
            cy.get('[data-testid="pedido-pagamento-1"]').should("contain", "Visa final 1111").and("contain", "R$ 74.00");
          });
        });
      });
    });
  });
});