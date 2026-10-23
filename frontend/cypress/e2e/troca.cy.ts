// Marco C - Troca de itens ou da compra inteira, notificação, cupom de troca e reentrada no estoque
// RF0041, RN0041, RN0043 (solicitar) | RF0043 (visualizar) | RF0042, RN0046 (autorizar e notificar)
// RF0044, RN0042 (confirmar recebimento) | RF0045 (cupom de troca) | RF0054 (reentrada no estoque)
// Cenários 8 a 11 do roteiro de demonstração.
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
  total: number;
}

interface Troca {
  id: number;
  tipo: string;
  status: string;
  valor: number;
  itens: { livroId: number; quantidade: number }[];
  cupomGerado: { codigo: string; valor: number } | null;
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

// Livro A: custo 40 -> R$ 52,00 | Livro B: custo 20 -> R$ 26,00
function livrosDeTeste() {
  return obterOuCriarLivro("Livro Cypress A", 40, 50).then((livroA) =>
    obterOuCriarLivro("Livro Cypress B", 20, 50).then((livroB) => ({ livroA, livroB }))
  );
}

function estoqueAtual(livro: Livro) {
  return cy.request("GET", `${API}/Livros`).then((lista) =>
    (lista.body as Livro[]).find((l) => l.id === livro.id)!.quantidadeEstoque
  );
}

function dadosCliente(nome: string, email: string) {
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
      { numero: "4111111111111111", nomeTitular: "Titular Visa", dataValidade: "2030-12-31", bandeira: "Visa", preferencial: true, codigoSeguranca: "123" },
    ],
  };
}

// Cliente com endereço de entrega (CEP 01310-000, frete R$ 12,00 + R$ 2,00 por unidade) e um cartão Visa.
function criarCliente(rotulo: string) {
  const sufixo = Date.now();
  return cy
    .request("POST", `${API}/Clientes`, dadosCliente(`Cliente Troca ${rotulo} ${sufixo}`, `cliente.troca.${rotulo}.${sufixo}@teste.com`))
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
      .request("POST", `${API}/Clientes`, dadosCliente("Admin", EMAIL_ADMIN))
      .then((resposta) => resposta.body as Cliente);
  });
}

// Pedido aprovado pago com o cartão do cliente (subtotal + frete da região 0).
function criarPedido(cliente: Cliente, itens: { livro: Livro; quantidade: number }[]) {
  const unidades = itens.reduce((soma, i) => soma + i.quantidade, 0);
  const total = itens.reduce((soma, i) => soma + i.livro.precoVenda * i.quantidade, 0) + 12 + 2 * unidades;
  return cy
    .request("POST", `${API}/Pedidos`, {
      clienteId: cliente.id,
      itens: itens.map((i) => ({ livroId: i.livro.id, quantidade: i.quantidade })),
      enderecoEntregaId: cliente.enderecos.find((e) => e.tipoEndereco === "Entrega")!.id,
      cartoes: [{ cartaoId: cliente.cartoes[0].id, valor: total }],
      codigosCupons: [],
    })
    .then((resposta) => {
      expect(resposta.body.status, "pedido aprovado").to.equal("APROVADA");
      return resposta.body as Pedido;
    });
}

// Leva o pedido até ENTREGUE pelos endpoints do administrador (RF0039, RF0040)
function entregar(pedido: Pedido) {
  cy.request("PUT", `${API}/Pedidos/${pedido.id}/despachar`);
  return cy.request("PUT", `${API}/Pedidos/${pedido.id}/entregar`).then((r) => r.body as Pedido);
}

function criarPedidoEntregue(cliente: Cliente, itens: { livro: Livro; quantidade: number }[]) {
  return criarPedido(cliente, itens).then((pedido) => entregar(pedido));
}

// Troca completa pela API: solicitação, autorização e recebimento (com retorno ao estoque)
function trocaConcluida(cliente: Cliente, pedido: Pedido, livro: Livro, quantidade: number) {
  return cy
    .request("POST", `${API}/Trocas`, {
      pedidoId: pedido.id,
      clienteId: cliente.id,
      tipo: "Item",
      itens: [{ livroId: livro.id, quantidade }],
      motivo: "Preparação Cypress",
    })
    .then((solicitada) => {
      const id = solicitada.body.id;
      cy.request("PUT", `${API}/Trocas/${id}/autorizar`);
      return cy
        .request("PUT", `${API}/Trocas/${id}/confirmar-recebimento`, { retornaEstoque: true })
        .then((r) => r.body as Troca);
    });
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

function esperarMensagens() {
  // As mensagens (snackbars) podem cobrir menus e botões
  cy.get("#notistack-snackbar", { timeout: 10000 }).should("not.exist");
}

function sair() {
  esperarMensagens();
  cy.get('[data-testid="botao-menu-usuario"]').click();
  cy.get('[data-testid="menu-item-sair"]').click();
}

function irParaMeusPedidos() {
  esperarMensagens();
  cy.get('[data-testid="botao-menu-usuario"]').click();
  cy.get('[data-testid="menu-item-meu-perfil"]').click();
  cy.get('[data-testid="aba-meus-pedidos"]').click();
}

function irParaTrocasDoAdmin(busca: string) {
  esperarMensagens();
  cy.get('[data-testid="link-nav-trocas"]').click();
  cy.get('[data-testid="input-busca-trocas"]').type(busca);
}

function adicionarLivro(livro: Livro, quantidade: number) {
  cy.get('[data-testid="link-nav-catalogo"]').click();
  cy.get(`[data-testid="card-livro-${livro.id}"]`).click();
  cy.get('[data-testid="input-quantidade-livro"]').clear().type(String(quantidade));
  cy.get('[data-testid="botao-adicionar-carrinho"]').click();
  cy.contains("adicionado ao carrinho").should("be.visible");
}

function irParaPagamento(cliente: Cliente, freteEsperado: string) {
  cy.get('[data-testid="link-nav-carrinho"]').click();
  cy.get('[data-testid="botao-ir-para-endereco"]').click();
  const entrega = cliente.enderecos.find((e) => e.tipoEndereco === "Entrega")!;
  cy.get(`[data-testid="radio-endereco-${entrega.id}"]`).click();
  cy.get('[data-testid="botao-continuar-pagamento"]').click();
  cy.get('[data-testid="resumo-frete"]').should("contain", freteEsperado);
}

function aplicarCupom(codigo: string) {
  cy.get('[data-testid="input-codigo-cupom"]').type(codigo);
  cy.get('[data-testid="botao-aplicar-cupom"]').click();
  cy.get(`[data-testid="cupom-aplicado-${codigo}"]`).should("exist");
}

// ======================================================================
describe("Troca - solicitação pelo cliente", () => {
  it("Cenário 8 - RN0043 - não permite solicitar troca de pedido que não está ENTREGUE", () => {
    livrosDeTeste().then(({ livroA }) => {
      criarCliente("cenario8").then((cliente) => {
        criarPedido(cliente, [{ livro: livroA, quantidade: 1 }]).then((aprovado) => {
          const solicitacao = {
            pedidoId: aprovado.id,
            clienteId: cliente.id,
            tipo: "Item",
            itens: [{ livroId: livroA.id, quantidade: 1 }],
            motivo: "Tentativa antes da entrega",
          };

          // APROVADA: troca recusada
          cy.request({ method: "POST", url: `${API}/Trocas`, body: solicitacao, failOnStatusCode: false }).then((resposta) => {
            expect(resposta.status).to.equal(400);
            expect(resposta.body).to.contain("Somente pedidos ENTREGUE");
          });

          // EM TRANSPORTE: troca recusada
          cy.request("PUT", `${API}/Pedidos/${aprovado.id}/despachar`);
          cy.request({ method: "POST", url: `${API}/Trocas`, body: { ...solicitacao, tipo: "Compra" }, failOnStatusCode: false })
            .then((resposta) => {
              expect(resposta.status).to.equal(400);
              expect(resposta.body).to.contain("EM TRANSPORTE");
            });
          cy.request("GET", `${API}/Trocas?pedidoId=${aprovado.id}`).its("body").should("have.length", 0);

          // Na consulta do cliente, o pedido não entregue não oferece a troca
          cy.visit(`${APP}/entrar`);
          entrarComo(cliente.email);
          irParaMeusPedidos();
          cy.get(`[data-testid="status-card-pedido-${aprovado.id}"]`).should("contain", "EM TRANSPORTE");
          cy.get(`[data-testid="botao-solicitar-troca-${aprovado.id}"]`).should("not.exist");
        });
      });
    });
  });

  it("Cenário 9 - RF0041 / RN0041 - troca de um item e troca da compra inteira", () => {
    livrosDeTeste().then(({ livroA, livroB }) => {
      criarCliente("cenario9").then((cliente) => {
        criarPedidoEntregue(cliente, [{ livro: livroA, quantidade: 2 }, { livro: livroB, quantidade: 1 }]).then((pedidoItem) => {
          criarPedidoEntregue(cliente, [{ livro: livroB, quantidade: 1 }]).then((pedidoCompra) => {
            cy.visit(`${APP}/entrar`);
            entrarComo(cliente.email);
            irParaMeusPedidos();

            // Troca de um item: 1 das 2 unidades do Livro A
            cy.get(`[data-testid="botao-solicitar-troca-${pedidoItem.id}"]`).click();
            cy.get(`[data-testid="formulario-troca-${pedidoItem.id}"]`).within(() => {
              cy.get(`[data-testid="input-quantidade-troca-${livroA.id}"]`).clear().type("1");
              cy.get('[data-testid="input-motivo-troca"]').type("Capa danificada");
              cy.get('[data-testid="botao-enviar-troca"]').click();
            });
            cy.contains("solicitada").should("be.visible");

            cy.request("GET", `${API}/Trocas?pedidoId=${pedidoItem.id}`).then((resposta) => {
              const trocas = resposta.body as Troca[];
              expect(trocas).to.have.length(1);
              expect(trocas[0].tipo).to.equal("Item");
              expect(trocas[0].status).to.equal("EM TROCA");
              expect(trocas[0].itens).to.deep.equal([{ livroId: livroA.id, titulo: livroA.titulo, quantidade: 1, precoUnitario: livroA.precoVenda }]);
              cy.get(`[data-testid="troca-do-pedido-${trocas[0].id}"]`).should("contain", "EM TROCA");
            });
            // A troca de um item mantém o pedido ENTREGUE (RN0041 só muda o pedido na troca da compra inteira)
            cy.request("GET", `${API}/Pedidos/${pedidoItem.id}`).its("body.status").should("equal", "ENTREGUE");

            // Troca da compra inteira: o pedido passa a EM TROCA
            esperarMensagens();
            cy.get(`[data-testid="botao-solicitar-troca-${pedidoCompra.id}"]`).click();
            cy.get(`[data-testid="formulario-troca-${pedidoCompra.id}"]`).within(() => {
              cy.get('[data-testid="radio-tipo-troca-compra"]').click();
              cy.get('[data-testid="input-motivo-troca"]').type("Não gostei");
              cy.get('[data-testid="botao-enviar-troca"]').click();
            });
            cy.get(`[data-testid="status-card-pedido-${pedidoCompra.id}"]`).should("contain", "EM TROCA");

            cy.request("GET", `${API}/Trocas?pedidoId=${pedidoCompra.id}`).then((resposta) => {
              expect(resposta.body).to.have.length(1);
              expect(resposta.body[0].tipo).to.equal("Compra");
              expect(resposta.body[0].status).to.equal("EM TROCA");
            });
            cy.request("GET", `${API}/Pedidos/${pedidoCompra.id}`).its("body.status").should("equal", "EM TROCA");
          });
        });
      });
    });
  });

  it("RF0041 - não permite trocar mais unidades do que as compradas e ainda não trocadas", () => {
    livrosDeTeste().then(({ livroA }) => {
      criarCliente("limite").then((cliente) => {
        criarPedidoEntregue(cliente, [{ livro: livroA, quantidade: 1 }]).then((pedido) => {
          const solicitacao = {
            pedidoId: pedido.id,
            clienteId: cliente.id,
            tipo: "Item",
            itens: [{ livroId: livroA.id, quantidade: 1 }],
            motivo: "",
          };
          cy.request("POST", `${API}/Trocas`, solicitacao);
          cy.request({ method: "POST", url: `${API}/Trocas`, body: solicitacao, failOnStatusCode: false }).then((resposta) => {
            expect(resposta.status).to.equal(400);
            expect(resposta.body).to.contain("superior à disponível para troca (0)");
          });
        });
      });
    });
  });
});

// ======================================================================
describe("Troca - administrador, notificação, cupom e estoque", () => {
  it("Cenário 10 - RF0043 / RF0042 / RN0046 / RF0044 / RN0042 / RF0045 / RF0054 - fluxo completo da troca", () => {
    livrosDeTeste().then(({ livroA, livroB }) => {
      obterOuCriarAdmin().then((admin) => {
        criarCliente("cenario10").then((cliente) => {
          criarPedidoEntregue(cliente, [{ livro: livroA, quantidade: 1 }, { livro: livroB, quantidade: 1 }]).then((pedido) => {
            estoqueAtual(livroB).then((estoqueAntes) => {
              // 1) Cliente solicita a troca do Livro B
              cy.visit(`${APP}/entrar`);
              entrarComo(cliente.email);
              irParaMeusPedidos();
              cy.get(`[data-testid="botao-solicitar-troca-${pedido.id}"]`).click();
              cy.get(`[data-testid="formulario-troca-${pedido.id}"]`).within(() => {
                cy.get(`[data-testid="input-quantidade-troca-${livroB.id}"]`).clear().type("1");
                cy.get('[data-testid="input-motivo-troca"]').type("Páginas faltando");
                cy.get('[data-testid="botao-enviar-troca"]').click();
              });
              cy.contains("solicitada").should("be.visible");

              cy.request("GET", `${API}/Trocas?pedidoId=${pedido.id}`).then((resposta) => {
                const id = (resposta.body as Troca[])[0].id;

                // 2) Administrador visualiza as trocas EM TROCA (RF0043) e autoriza (RF0042)
                sair();
                entrarComo(admin.email);
                irParaTrocasDoAdmin(cliente.nome);
                cy.get('[data-testid="filtro-status-trocas"]').click();
                cy.contains("li", "EM TROCA").click();
                cy.get(`[data-testid="status-troca-${id}"]`).should("contain", "EM TROCA");
                cy.get(`[data-testid="botao-autorizar-troca-${id}"]`).click();
                cy.contains("O cliente foi notificado").should("be.visible");
                cy.get(`[data-testid="linha-troca-${id}"]`).should("not.exist"); // saiu do filtro EM TROCA
                cy.get('[data-testid="filtro-status-trocas"]').click();
                cy.contains("li", "TROCA AUTORIZADA").click();
                cy.get(`[data-testid="status-troca-${id}"]`).should("contain", "TROCA AUTORIZADA");

                // 3) Cliente recebe a notificação (RN0046)
                sair();
                entrarComo(cliente.email);
                cy.get('[data-testid="contador-notificacoes"]').should("contain", "1");
                cy.get('[data-testid="botao-notificacoes"]').click();
                cy.contains('[data-testid^="notificacao-"]', `Sua troca #${id} do pedido #${pedido.id} foi autorizada`).click();
                cy.get("body").type("{esc}");
                cy.get('[data-testid="contador-notificacoes"] .MuiBadge-invisible').should("exist"); // lida

                // 4) Administrador confirma o recebimento e devolve ao estoque (RF0044, RN0042)
                sair();
                entrarComo(admin.email);
                irParaTrocasDoAdmin(cliente.nome);
                cy.get(`[data-testid="botao-confirmar-recebimento-${id}"]`).click();
                cy.get('[data-testid="botao-retorna-estoque-sim"]').click();
                cy.get(`[data-testid="status-troca-${id}"]`).should("contain", "TROCADO");
                cy.get(`[data-testid="cupom-troca-${id}"]`).should("contain", "TROCA-");

                // 5) Cupom de troca com o valor do item, sem frete (RF0045), e reentrada no estoque (RF0054)
                cy.request("GET", `${API}/Trocas?pedidoId=${pedido.id}`).then((final) => {
                  const troca = (final.body as Troca[])[0];
                  expect(troca.status).to.equal("TROCADO");
                  expect(troca.cupomGerado!.valor).to.equal(livroB.precoVenda);

                  cy.request("GET", `${API}/Cupons?clienteId=${cliente.id}`).then((cupons) => {
                    const cupom = cupons.body.find((c: { codigo: string }) => c.codigo === troca.cupomGerado!.codigo);
                    expect(cupom, "cupom disponível ao cliente").to.exist;
                    expect(cupom.tipo).to.equal("Troca");
                  });

                  // O cliente vê o cupom na sua lista de cupons
                  sair();
                  entrarComo(cliente.email);
                  cy.get('[data-testid="link-nav-cupons"]').click();
                  cy.get(`[data-testid="cupom-${troca.cupomGerado!.codigo}"]`).should("contain", `R$ ${livroB.precoVenda.toFixed(2)}`);
                });
                estoqueAtual(livroB).should("equal", estoqueAntes + 1);
              });
            });
          });
        });
      });
    });
  });

  it("RF0044 / RN0042 - troca da compra inteira recebida sem retorno ao estoque: pedido TROCADO", () => {
    livrosDeTeste().then(({ livroA }) => {
      obterOuCriarAdmin().then((admin) => {
        criarCliente("semretorno").then((cliente) => {
          criarPedidoEntregue(cliente, [{ livro: livroA, quantidade: 2 }]).then((pedido) => {
            cy.request("POST", `${API}/Trocas`, {
              pedidoId: pedido.id,
              clienteId: cliente.id,
              tipo: "Compra",
              itens: [],
              motivo: "Compra errada",
            }).then((solicitada) => {
              const id = solicitada.body.id;
              estoqueAtual(livroA).then((estoqueAntes) => {
                cy.visit(`${APP}/entrar`);
                entrarComo(admin.email);
                irParaTrocasDoAdmin(cliente.nome);
                cy.get(`[data-testid="botao-autorizar-troca-${id}"]`).click();
                cy.get(`[data-testid="status-troca-${id}"]`).should("contain", "TROCA AUTORIZADA");
                cy.request("GET", `${API}/Pedidos/${pedido.id}`).its("body.status").should("equal", "TROCA AUTORIZADA");

                esperarMensagens();
                cy.get(`[data-testid="botao-confirmar-recebimento-${id}"]`).click();
                cy.get('[data-testid="botao-retorna-estoque-nao"]').click();
                cy.get(`[data-testid="status-troca-${id}"]`).should("contain", "TROCADO");

                cy.request("GET", `${API}/Pedidos/${pedido.id}`).then((resposta) => {
                  expect(resposta.body.status).to.equal("TROCADO");
                  expect(resposta.body.historico.map((h: { status: string }) => h.status)).to.deep.equal([
                    "EM PROCESSAMENTO", "APROVADA", "EM TRANSPORTE", "ENTREGUE", "EM TROCA", "TROCA AUTORIZADA", "TROCADO",
                  ]);
                });
                // Cupom com o valor dos itens (2 x Livro A, sem frete) e estoque inalterado
                cy.request("GET", `${API}/Trocas?pedidoId=${pedido.id}`).then((resposta) => {
                  expect(resposta.body[0].retornaEstoque).to.equal(false);
                  expect(resposta.body[0].cupomGerado.valor).to.equal(livroA.precoVenda * 2);
                });
                estoqueAtual(livroA).should("equal", estoqueAntes);
              });
            });
          });
        });
      });
    });
  });

  it("Cenário 11 - RF0045 / RF0037 - cupom de troca gerado é usado em uma nova compra", () => {
    livrosDeTeste().then(({ livroA, livroB }) => {
      criarCliente("cenario11").then((cliente) => {
        criarPedidoEntregue(cliente, [{ livro: livroB, quantidade: 1 }]).then((pedido) => {
          trocaConcluida(cliente, pedido, livroB, 1).then((troca) => {
            const codigo = troca.cupomGerado!.codigo;
            const valorCupom = troca.cupomGerado!.valor; // R$ 26,00 (Livro B)

            // Nova compra: Livro A (R$ 52,00) + frete R$ 14,00 = R$ 66,00
            cy.visit(`${APP}/entrar`);
            entrarComo(cliente.email);
            adicionarLivro(livroA, 1);
            irParaPagamento(cliente, "R$ 14.00");
            aplicarCupom(codigo);
            cy.get('[data-testid="resumo-cupons"]').should("contain", `R$ ${valorCupom.toFixed(2)}`);
            cy.get('[data-testid="resumo-cartao"]').should("contain", `R$ ${(66 - valorCupom).toFixed(2)}`);

            cy.get(`[data-testid="checkbox-cartao-${cliente.cartoes[0].id}"]`).click();
            cy.get('[data-testid="botao-confirmar-pedido"]').click();
            cy.get('[data-testid="pedido-status"]').should("contain", "APROVADA");
            cy.get('[data-testid="pedido-pagamento-0"]').should("contain", `Cupom ${codigo}`).and("contain", `R$ ${valorCupom.toFixed(2)}`);

            // O cupom foi consumido e não pode ser usado de novo
            cy.request("GET", `${API}/Cupons?clienteId=${cliente.id}`).then((resposta) => {
              expect(resposta.body.some((c: { codigo: string }) => c.codigo === codigo), "cupom consumido").to.equal(false);
            });
          });
        });
      });
    });
  });
});
