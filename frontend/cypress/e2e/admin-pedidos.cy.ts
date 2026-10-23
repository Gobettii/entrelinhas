// Marco B - Administrador consulta pedidos, despacha e confirma a entrega; cliente acompanha o status
// RF0039, RN0039 (APROVADA -> EM TRANSPORTE) | RF0040, RN0040 (EM TRANSPORTE -> ENTREGUE)
// Cenário 7 do roteiro de demonstração.
// Os endpoints de administrador são abertos, sem autenticação (decisão declarada).

export {}; // torna o arquivo um módulo, para não colidir com as declarações de outros specs

const API = "http://localhost:5128/api";
const APP = "http://localhost:5173";
const EMAIL_ADMIN = "admin@entrelinhas.com";

interface Livro {
  id: number;
  titulo: string;
  precoVenda: number;
  quantidadeEstoque: number;
}

interface Cliente {
  id: number;
  nome: string;
  email: string;
  ativo: boolean;
  enderecos: { id: number; tipoEndereco: string }[];
  cartoes: { id: number; bandeira: string }[];
}

interface Pedido {
  id: number;
  status: string;
  historico: { status: string }[];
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
      .then((criado) => reporEstoque(criado.body as Livro, custo, quantidade));
  });
}

function dadosCliente(nome: string, email: string, numeroCartao: string) {
  const sufixo = Date.now();
  return {
    nome,
    genero: "Masculino",
    dataNascimento: "1990-01-01",
    cpf: `${sufixo}${Math.floor(Math.random() * 10)}`.slice(-11),
    email,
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
      { numero: numeroCartao, nomeTitular: "Titular Visa", dataValidade: "2030-12-31", bandeira: "Visa", preferencial: true, codigoSeguranca: "123" },
    ],
  };
}

// Cliente com endereço de entrega (CEP 01310-000) e um cartão Visa.
// Cartão terminado em 0000 é recusado pela operadora simulada.
function criarCliente(rotulo: string, numeroCartao = "4111111111111111") {
  const sufixo = Date.now();
  return cy
    .request("POST", `${API}/Clientes`, dadosCliente(`Cliente Admin ${rotulo} ${sufixo}`, `cliente.admin.${rotulo}.${sufixo}@teste.com`, numeroCartao))
    .then((resposta) => resposta.body as Cliente);
}

// O administrador é o cliente com o e-mail admin@entrelinhas.com; cria se ainda não existir.
function obterOuCriarAdmin() {
  return cy.request("GET", `${API}/Clientes`).then((lista) => {
    const existente = (lista.body as Cliente[]).find((c) => c.email === EMAIL_ADMIN);
    if (existente) {
      expect(existente.ativo, "administrador ativo").to.equal(true);
      return cy.wrap(existente);
    }
    return cy
      .request("POST", `${API}/Clientes`, dadosCliente("Admin", EMAIL_ADMIN, "4111111111111111"))
      .then((resposta) => resposta.body as Cliente);
  });
}

// Pedido de 1x Livro A (R$ 52,00 + frete R$ 14,00), pago com o cartão do cliente.
function criarPedido(cliente: Cliente, livro: Livro) {
  return cy
    .request("POST", `${API}/Pedidos`, {
      clienteId: cliente.id,
      itens: [{ livroId: livro.id, quantidade: 1 }],
      enderecoEntregaId: cliente.enderecos.find((e) => e.tipoEndereco === "Entrega")!.id,
      cartoes: [{ cartaoId: cliente.cartoes[0].id, valor: livro.precoVenda + 14 }],
      codigosCupons: [],
    })
    .then((resposta) => resposta.body as Pedido);
}

// ---------- Ações de interface ----------

// A sessão vive só em memória: depois do primeiro acesso só se navega por links.
function entrarComo(email: string) {
  cy.contains(email)
    .parents(".MuiCard-root")
    .within(() => {
      cy.contains("Entrar").click();
    });
}

function sair() {
  // As mensagens (snackbars) podem cobrir o menu
  cy.get("#notistack-snackbar", { timeout: 10000 }).should("not.exist");
  cy.get('[data-testid="botao-menu-usuario"]').click();
  cy.get('[data-testid="menu-item-sair"]').click();
}

// ======================================================================
describe("Administrador - despacho e entrega de pedidos", () => {
  it("Cenário 7 - RF0039 / RN0039 / RF0040 / RN0040 - APROVADA -> EM TRANSPORTE -> ENTREGUE, acompanhado pelo cliente", () => {
    obterOuCriarLivro("Livro Cypress A", 40, 50).then((livro) => {
      obterOuCriarAdmin().then((admin) => {
        criarCliente("cenario7").then((cliente) => {
          criarPedido(cliente, livro).then((pedido) => {
            expect(pedido.status).to.equal("APROVADA");
            const id = pedido.id;

            // Administrador consulta os pedidos
            cy.visit(`${APP}/entrar`);
            entrarComo(admin.email);
            cy.get('[data-testid="input-busca-pedidos"]').type(cliente.nome);
            cy.get(`[data-testid="linha-pedido-${id}"]`).should("exist");
            cy.get(`[data-testid="status-pedido-${id}"]`).should("contain", "APROVADA");
            cy.get(`[data-testid="botao-confirmar-entrega-${id}"]`).should("not.exist"); // ainda não despachado

            // Despacho: APROVADA -> EM TRANSPORTE (RF0039 / RN0039)
            cy.get(`[data-testid="botao-despachar-${id}"]`).click();
            cy.get(`[data-testid="status-pedido-${id}"]`).should("contain", "EM TRANSPORTE");
            cy.get(`[data-testid="botao-despachar-${id}"]`).should("not.exist");

            // Entrega: EM TRANSPORTE -> ENTREGUE (RF0040 / RN0040)
            cy.get(`[data-testid="botao-confirmar-entrega-${id}"]`).click();
            cy.get(`[data-testid="status-pedido-${id}"]`).should("contain", "ENTREGUE");
            cy.get(`[data-testid="botao-confirmar-entrega-${id}"]`).should("not.exist");

            // Consulta filtrada por status
            cy.get('[data-testid="filtro-status-pedidos"]').click();
            cy.contains("li", "ENTREGUE").click();
            cy.get(`[data-testid="linha-pedido-${id}"]`).should("exist");

            // Histórico gravado com as quatro etapas
            cy.request("GET", `${API}/Pedidos/${id}`).then((resposta) => {
              expect(resposta.body.status).to.equal("ENTREGUE");
              expect(resposta.body.historico.map((h: { status: string }) => h.status)).to.deep.equal([
                "EM PROCESSAMENTO",
                "APROVADA",
                "EM TRANSPORTE",
                "ENTREGUE",
              ]);
            });

            // O cliente consulta os pedidos e vê o novo status
            sair();
            entrarComo(cliente.email);
            cy.get('[data-testid="botao-menu-usuario"]').click();
            cy.get('[data-testid="menu-item-meu-perfil"]').click();
            cy.get('[data-testid="aba-meus-pedidos"]').click();
            cy.get(`[data-testid="status-card-pedido-${id}"]`).should("contain", "ENTREGUE");
            cy.get(`[data-testid="historico-pedido-${id}"]`)
              .should("contain", "APROVADA")
              .and("contain", "EM TRANSPORTE")
              .and("contain", "ENTREGUE");
          });
        });
      });
    });
  });

  it("RN0039 / RN0040 - não despacha compra REPROVADA nem confirma entrega de compra não despachada", () => {
    obterOuCriarLivro("Livro Cypress A", 40, 50).then((livro) => {
      obterOuCriarAdmin().then((admin) => {
        criarCliente("reprovado", "4111111111110000").then((reprovado) => {
          criarCliente("aprovado").then((aprovado) => {
            criarPedido(reprovado, livro).then((pedidoReprovado) => {
              criarPedido(aprovado, livro).then((pedidoAprovado) => {
                expect(pedidoReprovado.status).to.equal("REPROVADA");
                expect(pedidoAprovado.status).to.equal("APROVADA");

                // Só compras APROVADAS podem ser despachadas
                cy.request({ method: "PUT", url: `${API}/Pedidos/${pedidoReprovado.id}/despachar`, failOnStatusCode: false })
                  .then((resposta) => {
                    expect(resposta.status).to.equal(400);
                    expect(resposta.body).to.contain("REPROVADA");
                  });

                // Só compras EM TRANSPORTE podem ter a entrega confirmada
                cy.request({ method: "PUT", url: `${API}/Pedidos/${pedidoAprovado.id}/entregar`, failOnStatusCode: false })
                  .then((resposta) => {
                    expect(resposta.status).to.equal(400);
                    expect(resposta.body).to.contain("EM TRANSPORTE");
                  });
                cy.request("GET", `${API}/Pedidos/${pedidoAprovado.id}`).its("body.status").should("equal", "APROVADA");

                // Na tela do administrador, a compra REPROVADA não oferece despacho
                cy.visit(`${APP}/entrar`);
                entrarComo(admin.email);
                cy.get('[data-testid="input-busca-pedidos"]').type(reprovado.nome);
                cy.get(`[data-testid="status-pedido-${pedidoReprovado.id}"]`).should("contain", "REPROVADA");
                cy.get(`[data-testid="botao-despachar-${pedidoReprovado.id}"]`).should("not.exist");
              });
            });
          });
        });
      });
    });
  });
});
