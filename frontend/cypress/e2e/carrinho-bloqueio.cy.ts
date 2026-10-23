// Marco D - Carrinho no servidor: bloqueio temporário, expiração, aviso e revalidação de estoque
// RN0044 (bloqueio com prazo parametrizado e aviso antes de expirar) | RN0045 (retirar itens desbloqueados)
// RNF0042 (itens removidos aparecem no carrinho e a compra fica desabilitada) | RN0032 (revalidar estoque)
// Cenário 6 do roteiro de demonstração.
// A expiração é simulada por POST /api/Carrinho/{clienteId}/simular-expiracao (só em Development).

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
  email: string;
  enderecos: { id: number; tipoEndereco: string }[];
  cartoes: { id: number; bandeira: string }[];
}

interface ItemCarrinho {
  livroId: number;
  quantidade: number;
  expirado: boolean;
}

// ---------- Preparação de dados (via API) ----------

// Livro novo a cada teste: um carrinho deixado por outro teste nunca bloqueia o estoque deste.
function criarLivro(rotulo: string, quantidade: number) {
  const sufixo = Date.now();
  return cy
    .request("POST", `${API}/Livros`, {
      autor: "Autor Cypress",
      categoria: "Teste",
      ano: 2024,
      titulo: `Livro Bloqueio ${rotulo} ${sufixo}`,
      editora: "Editora Cypress",
      edicao: "1",
      isbn: `978${sufixo}`.slice(0, 13),
      numeroPaginas: 200,
      sinopse: "Livro de teste do bloqueio no carrinho",
      altura: 21,
      largura: 14,
      peso: 0.4,
      profundidade: 2,
      grupoPrecificacaoId: 1,
      codigoBarras: `789${sufixo}`.slice(0, 13),
    })
    .then((criado) =>
      cy
        .request("POST", `${API}/Livros/${criado.body.id}/estoque`, {
          quantidade,
          valorCusto: 20,
          fornecedor: "Fornecedor Cypress",
          dataEntrada: "2026-10-04",
        })
        .then((entrada) => entrada.body as Livro)
    );
}

function criarCliente(rotulo: string) {
  const sufixo = Date.now();
  return cy
    .request("POST", `${API}/Clientes`, {
      nome: `Cliente Carrinho ${rotulo} ${sufixo}`,
      genero: "Masculino",
      dataNascimento: "1990-01-01",
      cpf: `${sufixo}${Math.floor(Math.random() * 10)}`.slice(-11),
      email: `cliente.carrinho.${rotulo}.${sufixo}@teste.com`,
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
      ],
    })
    .then((resposta) => resposta.body as Cliente);
}

function adicionarPelaApi(cliente: Cliente, livro: Livro, quantidade: number) {
  return cy.request("POST", `${API}/Carrinho/${cliente.id}/itens`, { livroId: livro.id, quantidade });
}

function simularExpiracao(cliente: Cliente, minutosRestantes = 0) {
  return cy.request("POST", `${API}/Carrinho/${cliente.id}/simular-expiracao?minutosRestantes=${minutosRestantes}`);
}

function itensDoCarrinho(cliente: Cliente) {
  return cy.request("GET", `${API}/Carrinho/${cliente.id}`).then((r) => r.body.itens as ItemCarrinho[]);
}

// Compra direta pela API, pagando com o cartão do cliente (frete da região 0: R$ 12,00 + R$ 2,00 por unidade)
function comprarPelaApi(cliente: Cliente, livro: Livro, quantidade: number, falharSeRecusada = true) {
  return cy.request({
    method: "POST",
    url: `${API}/Pedidos`,
    body: {
      clienteId: cliente.id,
      itens: [{ livroId: livro.id, quantidade }],
      enderecoEntregaId: cliente.enderecos.find((e) => e.tipoEndereco === "Entrega")!.id,
      cartoes: [{ cartaoId: cliente.cartoes[0].id, valor: livro.precoVenda * quantidade + 12 + 2 * quantidade }],
      codigosCupons: [],
    },
    failOnStatusCode: falharSeRecusada,
  });
}

// ---------- Ações de interface ----------

function entrarComo(email: string) {
  cy.contains(email)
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

function irParaCarrinho() {
  cy.get("#notistack-snackbar", { timeout: 10000 }).should("not.exist");
  cy.get('[data-testid="link-nav-carrinho"]').click();
}

// ======================================================================
describe("Carrinho - bloqueio temporário dos itens", () => {
  it("Cenário 6 - RN0044 / RN0045 / RNF0042 - itens expirados são retirados, a compra fica desabilitada e o readicionar bloqueia de novo", () => {
    criarLivro("cenario6a", 5).then((livroA) => {
      criarLivro("cenario6b", 5).then((livroB) => {
        criarCliente("cenario6").then((cliente) => {
          cy.visit(`${APP}/entrar`);
          entrarComo(cliente.email);
          adicionarLivro(livroA, 1);
          adicionarLivro(livroB, 2);

          irParaCarrinho();
          cy.get('[data-testid="tempo-bloqueio"]').should("be.visible"); // prazo do bloqueio (parametrizado)
          cy.get('[data-testid="botao-ir-para-endereco"]').should("not.be.disabled");

          // O prazo acaba (contado a partir do último item incluído)
          simularExpiracao(cliente);
          cy.get('[data-testid="link-nav-catalogo"]').click();
          irParaCarrinho();

          // RNF0042: os itens removidos aparecem na listagem e a opção de comprar fica desabilitada
          cy.get('[data-testid="aviso-itens-expirados"]').should("be.visible");
          cy.get(`[data-testid="item-expirado-${livroA.id}"]`).should("exist");
          cy.get(`[data-testid="item-expirado-${livroB.id}"]`).should("exist");
          cy.get(`[data-testid="item-carrinho-${livroA.id}"]`).should("not.exist");
          cy.get('[data-testid="botao-ir-para-endereco"]').should("be.disabled");

          // RN0045: todos os itens do produto desbloqueado saem do carrinho e deixam de bloquear o estoque
          itensDoCarrinho(cliente).then((itens) => {
            expect(itens.every((i) => i.expirado), "todos expirados").to.equal(true);
          });

          // Readicionar o item bloqueia de novo (RN0044) e libera a compra quando não restam expirados
          cy.get(`[data-testid="botao-readicionar-${livroA.id}"]`).click();
          cy.get(`[data-testid="item-carrinho-${livroA.id}"]`).should("exist");
          cy.get(`[data-testid="quantidade-item-${livroA.id}"]`).should("have.text", "1");
          cy.get('[data-testid="botao-ir-para-endereco"]').should("be.disabled"); // Livro B ainda expirado
          cy.get(`[data-testid="botao-readicionar-${livroB.id}"]`).click();
          cy.get(`[data-testid="quantidade-item-${livroB.id}"]`).should("have.text", "2");
          cy.get('[data-testid="aviso-itens-expirados"]').should("not.exist");
          cy.get('[data-testid="botao-ir-para-endereco"]').should("not.be.disabled");
        });
      });
    });
  });

  it("RN0044 - avisa o cliente antes de o bloqueio expirar", () => {
    criarLivro("aviso", 3).then((livro) => {
      criarCliente("aviso").then((cliente) => {
        cy.visit(`${APP}/entrar`);
        entrarComo(cliente.email);
        adicionarLivro(livro, 1);

        irParaCarrinho();
        cy.get('[data-testid="aviso-expiracao-proxima"]').should("not.exist");

        // Falta 1 minuto: dentro da janela de aviso (parametrizada; 5 minutos no DRS)
        simularExpiracao(cliente, 1);
        cy.get('[data-testid="link-nav-catalogo"]').click();
        irParaCarrinho();
        cy.get('[data-testid="aviso-expiracao-proxima"]').should("be.visible").and("contain", "expira");
      });
    });
  });

  it("RN0044 - item bloqueado no carrinho de um cliente fica indisponível para os demais", () => {
    criarLivro("disputado", 1).then((livro) => {
      criarCliente("bloqueia").then((primeiro) => {
        criarCliente("espera").then((segundo) => {
          adicionarPelaApi(primeiro, livro, 1);

          // O segundo cliente vê o livro indisponível e não consegue comprá-lo
          cy.visit(`${APP}/entrar`);
          entrarComo(segundo.email);
          cy.get(`[data-testid="card-livro-${livro.id}"]`).click();
          cy.get('[data-testid="livro-estoque"]').should("contain", "Indisponível");
          cy.get('[data-testid="botao-adicionar-carrinho"]').should("be.disabled");
          comprarPelaApi(segundo, livro, 1, false).then((resposta) => {
            expect(resposta.status).to.equal(400);
            expect(resposta.body).to.contain("não está disponível em estoque");
          });
          cy.request({
            method: "POST",
            url: `${API}/Carrinho/${segundo.id}/itens`,
            body: { livroId: livro.id, quantidade: 1 },
            failOnStatusCode: false,
          }).then((resposta) => {
            expect(resposta.status).to.equal(400);
            expect(resposta.body).to.contain("não está disponível em estoque");
          });

          // Expirado o bloqueio do primeiro, o livro volta a ficar disponível
          simularExpiracao(primeiro);
          cy.request({
            method: "POST",
            url: `${API}/Carrinho/${segundo.id}/itens`,
            body: { livroId: livro.id, quantidade: 1 },
          }).its("status").should("equal", 200);
        });
      });
    });
  });
});

// ======================================================================
describe("Carrinho - revalidação do estoque", () => {
  it("RN0032 - entre a adição e a finalização, o carrinho ajusta quantidades, remove indisponíveis e alerta o cliente", () => {
    criarLivro("ajuste", 2).then((ajustado) => {
      criarLivro("esgotado", 1).then((esgotado) => {
        criarCliente("revalida").then((cliente) => {
          criarCliente("concorrente").then((concorrente) => {
            cy.visit(`${APP}/entrar`);
            entrarComo(cliente.email);
            adicionarLivro(ajustado, 2);
            adicionarLivro(esgotado, 1);

            // O bloqueio expira e, nesse intervalo, outro cliente compra parte do estoque
            simularExpiracao(cliente);
            comprarPelaApi(concorrente, ajustado, 1).its("body.status").should("equal", "APROVADA");
            comprarPelaApi(concorrente, esgotado, 1).its("body.status").should("equal", "APROVADA");

            // Ao readicionar, o carrinho revalida: Livro ajustado cai para 1, o esgotado sai
            irParaCarrinho();
            cy.get(`[data-testid="botao-readicionar-${ajustado.id}"]`).click();
            cy.get('[data-testid="aviso-revalidacao"]')
              .should("be.visible")
              .and("contain", ajustado.titulo)
              .and("contain", "1");
            cy.get(`[data-testid="quantidade-item-${ajustado.id}"]`).should("have.text", "1");

            cy.get(`[data-testid="botao-readicionar-${esgotado.id}"]`).click();
            cy.get('[data-testid="aviso-revalidacao"]').should("contain", esgotado.titulo);
            cy.get(`[data-testid="item-carrinho-${esgotado.id}"]`).should("not.exist");
            cy.get(`[data-testid="item-expirado-${esgotado.id}"]`).should("not.exist");

            itensDoCarrinho(cliente).then((itens) => {
              expect(itens).to.have.length(1);
              expect(itens[0].livroId).to.equal(ajustado.id);
              expect(itens[0].quantidade).to.equal(1);
              expect(itens[0].expirado).to.equal(false);
            });
          });
        });
      });
    });
  });
});
