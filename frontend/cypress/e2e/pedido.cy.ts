// Entrega de 06/10 - Criação de pedido (caminho feliz completo)
// RF0031, RF0032, RN0031 | RF0033 | RF0034 | RF0035, RN0023 | RF0036, RF0037, RN0024, RN0025
// RN0033, RN0034, RN0035, RN0036 | RF0038 | RNF0011, RNF0012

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
      .then((criado) => {
        if (quantidade <= 0) {
          return cy.wrap(criado.body as Livro);
        }
        return cy
          .request("POST", `${API}/Livros/${criado.body.id}/estoque`, {
            quantidade,
            valorCusto: custo,
            fornecedor: "Fornecedor Cypress",
            dataEntrada: "2026-10-04",
          })
          .then((entrada) => entrada.body as Livro);
      });
  });
}

// Cliente com endereço de cobrança, endereço de entrega (CEP 01310-000) e 1 ou 2 cartões.
// numeroPrimeiroCartao permite um cartão que a operadora simulada recusa (final 0000).
function criarCliente(rotulo: string, cartoes: number = 1, numeroPrimeiroCartao?: string) {
  const sufixo = Date.now();
  const listaCartoes = [
    { numero: numeroPrimeiroCartao ?? "4111111111111111", nomeTitular: "Titular Visa", dataValidade: "2030-12-31", bandeira: "Visa", preferencial: true, codigoSeguranca: "123" },
    { numero: "5555555555554444", nomeTitular: "Titular Master", dataValidade: "2030-12-31", bandeira: "Mastercard", preferencial: false, codigoSeguranca: "321" },
  ].slice(0, cartoes);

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
      cartoesCredito: listaCartoes,
    })
    .then((resposta) => resposta.body as Cliente);
}

// Livro A: custo 40 -> R$ 52,00 | Livro B: custo 20 -> R$ 26,00 (margem de 30%)
function prepararCenario(rotulo: string, cartoes: number = 1, numeroPrimeiroCartao?: string) {
  return obterOuCriarLivro("Livro Cypress A", 40, 50).then((livroA) =>
    obterOuCriarLivro("Livro Cypress B", 20, 50).then((livroB) =>
      criarCliente(rotulo, cartoes, numeroPrimeiroCartao).then((cliente) => ({ livroA, livroB, cliente }))
    )
  );
}

function estoqueAtual(livro: Livro) {
  return cy.request("GET", `${API}/Livros`).then((lista) =>
    (lista.body as Livro[]).find((l) => l.id === livro.id)!.quantidadeEstoque
  );
}

function criarCupom(codigo: string, tipo: "Troca" | "Promocional", valor: number, clienteId?: number) {
  return cy.request("POST", `${API}/Cupons`, { codigo, tipo, valor, clienteId });
}

function entregaCadastrada(cliente: Cliente) {
  return cliente.enderecos.find((e) => e.tipoEndereco === "Entrega")!;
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

function irParaEndereco() {
  cy.get('[data-testid="link-nav-carrinho"]').click();
  cy.get('[data-testid="botao-ir-para-endereco"]').click();
}

function irParaPagamento(cliente: Cliente, freteEsperado: string) {
  irParaEndereco();
  cy.get(`[data-testid="radio-endereco-${entregaCadastrada(cliente).id}"]`).click();
  cy.get('[data-testid="botao-continuar-pagamento"]').click();
  cy.get('[data-testid="resumo-frete"]').should("contain", freteEsperado);
}

function preencherNovoEndereco(cep: string) {
  cy.get('[data-testid="botao-novo-endereco"]').click();
  cy.get('[data-testid="input-novo-endereco-tag"]').type("Casa de Praia");
  cy.get('[data-testid="input-novo-endereco-logradouro"]').type("das Palmeiras");
  cy.get('[data-testid="input-novo-endereco-numero"]').type("77");
  cy.get('[data-testid="input-novo-endereco-bairro"]').type("Savassi");
  cy.get('[data-testid="input-novo-endereco-cep"]').type(cep);
  cy.get('[data-testid="input-novo-endereco-cidade"]').type("Belo Horizonte");
  cy.get('[data-testid="input-novo-endereco-estado"]').type("MG");
}

function adicionarCartaoNovo(bandeira: string, incorporar: boolean) {
  // As mensagens (snackbars) ficam ~5s no canto inferior esquerdo e podem cobrir o botão
  cy.get("#notistack-snackbar", { timeout: 10000 }).should("not.exist");

  cy.get('[data-testid="input-novo-cartao-numero"]').type("6362970000457013");
  cy.get('[data-testid="input-novo-cartao-nome"]').type("Titular Novo");
  cy.get('[data-testid="input-novo-cartao-bandeira"]').type(bandeira);
  cy.get('[data-testid="input-novo-cartao-cvv"]').type("999");
  if (incorporar) {
    cy.get('[data-testid="checkbox-incorporar-cartao"]').click();
  }
  cy.get('[data-testid="botao-adicionar-cartao-novo"]').click();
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

  // O status fica gravado no pedido, e o histórico mostra as duas etapas (RF0038 -> RN0038)
  return cy.get('[data-testid="pedido-numero"]').invoke("text").then((texto) => {
    const id = texto.replace(/\D/g, "");
    return cy.request("GET", `${API}/Pedidos/${id}`).then((resposta) => {
      expect(resposta.body.status).to.equal("APROVADA");
      expect(resposta.body.historico.map((h: { status: string }) => h.status)).to.deep.equal([
        "EM PROCESSAMENTO",
        "APROVADA",
      ]);
      return resposta.body;
    });
  });
}

function confirmarERejeitar(trecho: string) {
  cy.get('[data-testid="botao-confirmar-pedido"]').click();
  cy.contains(trecho).should("be.visible");
  cy.get('[data-testid="confirmacao-pedido"]').should("not.exist");
}

// ======================================================================
describe("Criação de pedido - carrinho de compra", () => {
  it("RF0031 / RF0032 - deve incluir mais de um livro e alterar as quantidades dos itens", () => {
    prepararCenario("carrinho").then(({ livroA, livroB, cliente }) => {
      entrarComo(cliente);
      adicionarLivro(livroA, 2); // quantidade definida na adição (RF0032)
      adicionarLivro(livroB, 1);

      cy.get('[data-testid="link-nav-carrinho"]').click();
      cy.get(`[data-testid="item-carrinho-${livroA.id}"]`).should("exist");
      cy.get(`[data-testid="item-carrinho-${livroB.id}"]`).should("exist");
      cy.get(`[data-testid="quantidade-item-${livroA.id}"]`).should("have.text", "2");
      cy.get('[data-testid="total-carrinho"]').should("contain", "R$ 130.00");

      // alterar a quantidade na visualização do carrinho (RF0032)
      cy.get(`[data-testid="botao-aumentar-${livroA.id}"]`).click();
      cy.get(`[data-testid="quantidade-item-${livroA.id}"]`).should("have.text", "3");
      cy.get('[data-testid="total-carrinho"]').should("contain", "R$ 182.00");

      cy.get(`[data-testid="botao-diminuir-${livroA.id}"]`).click();
      cy.get(`[data-testid="quantidade-item-${livroA.id}"]`).should("have.text", "2");

      // excluir item do carrinho (RF0031)
      cy.get(`[data-testid="botao-remover-${livroB.id}"]`).click();
      cy.get(`[data-testid="item-carrinho-${livroB.id}"]`).should("not.exist");
      cy.get('[data-testid="total-carrinho"]').should("contain", "R$ 104.00");
    });
  });

  it("RN0031 - não deve permitir item indisponível nem quantidade acima do estoque", () => {
    obterOuCriarLivro("Livro Cypress Escasso", 10, 2).then((escasso) => {
      obterOuCriarLivro("Livro Cypress Sem Estoque", 10, 0).then((semEstoque) => {
        criarCliente("rn0031").then((cliente) => {
          entrarComo(cliente);

          // estoque de 2 unidades: pedir 3 é recusado
          cy.get(`[data-testid="card-livro-${escasso.id}"]`).click();
          cy.get('[data-testid="input-quantidade-livro"]').clear().type("3");
          cy.get('[data-testid="botao-adicionar-carrinho"]').click();
          cy.contains("acima do estoque disponível (2)").should("be.visible");

          // 2 unidades são aceitas; uma terceira (somando ao carrinho) é recusada
          cy.get('[data-testid="input-quantidade-livro"]').clear().type("2");
          cy.get('[data-testid="botao-adicionar-carrinho"]').click();
          cy.contains('2x "Livro Cypress Escasso" adicionado ao carrinho').should("be.visible");
          cy.get('[data-testid="input-quantidade-livro"]').clear().type("1");
          cy.get('[data-testid="botao-adicionar-carrinho"]').click();

          cy.get('[data-testid="link-nav-carrinho"]').click();
          cy.get(`[data-testid="quantidade-item-${escasso.id}"]`).should("have.text", "2");

          // livro sem estoque: indisponível e sem como adicionar
          cy.get('[data-testid="link-nav-catalogo"]').click();
          cy.get(`[data-testid="card-livro-${semEstoque.id}"]`).click();
          cy.get('[data-testid="livro-estoque"]').should("contain", "Indisponível");
          cy.get('[data-testid="botao-adicionar-carrinho"]').should("be.disabled");
        });
      });
    });
  });
});

// ======================================================================
describe("Criação de pedido - endereço de entrega e cartão", () => {
  it("RF0033 / RF0034 / RF0035 / RF0036 / RF0038 - compra com endereço e cartão já cadastrados", () => {
    prepararCenario("cadastrados").then(({ livroA, livroB, cliente }) => {
      entrarComo(cliente);
      adicionarLivro(livroA, 1);
      adicionarLivro(livroB, 1);
      irParaPagamento(cliente, "R$ 16.00"); // RF0034: região 0 (R$ 12) + 2 unidades x R$ 2

      cy.get('[data-testid="resumo-subtotal"]').should("contain", "R$ 78.00");
      cy.get('[data-testid="resumo-total"]').should("contain", "R$ 94.00");

      cy.get(`[data-testid="checkbox-cartao-${cliente.cartoes[0].id}"]`).click();
      confirmarEVerificarStatus();

      cy.get('[data-testid="pedido-total"]').should("contain", "R$ 94.00");
      cy.get('[data-testid="pedido-pagamento-0"]').should("contain", "Visa final 1111");
    });
  });

  it("RF0035 / RF0036 / RN0023 / RN0024 - compra com novo endereço e novo cartão, incorporados ao perfil", () => {
    prepararCenario("novos").then(({ livroA, livroB, cliente }) => {
      entrarComo(cliente);
      adicionarLivro(livroA, 1);
      adicionarLivro(livroB, 1);
      irParaEndereco();

      preencherNovoEndereco("30130-000");
      cy.get('[data-testid="checkbox-incorporar-endereco"]').click();
      cy.get('[data-testid="botao-usar-novo-endereco"]').click();
      cy.get('[data-testid="botao-continuar-pagamento"]').click();
      cy.get('[data-testid="resumo-frete"]').should("contain", "R$ 22.00"); // região 3 (R$ 18) + 2 x R$ 2

      adicionarCartaoNovo("Elo", true);
      confirmarEVerificarStatus();

      cy.get('[data-testid="pedido-endereco"]').should("contain", "30130-000");
      cy.get('[data-testid="pedido-pagamento-0"]').should("contain", "Elo final 7013");

      // o novo endereço e o novo cartão passaram a fazer parte do perfil
      cy.request("GET", `${API}/Clientes/${cliente.id}`).then((resposta) => {
        expect(resposta.body.enderecos).to.have.length(3);
        const incorporado = resposta.body.enderecos.find((e: { nome: string }) => e.nome === "Casa de Praia");
        expect(incorporado.tipoEndereco).to.equal("Entrega");
        expect(resposta.body.cartoes).to.have.length(2);
        expect(resposta.body.cartoes.some((c: { bandeira: string }) => c.bandeira === "Elo")).to.equal(true);
      });
    });
  });

  it("RN0023 - o novo endereço deve ter todos os campos obrigatórios", () => {
    prepararCenario("rn0023").then(({ livroA, cliente }) => {
      entrarComo(cliente);
      adicionarLivro(livroA, 1);
      irParaEndereco();

      cy.get('[data-testid="botao-novo-endereco"]').click();
      cy.get('[data-testid="input-novo-endereco-tag"]').type("Incompleto"); // faltam logradouro, número etc.
      cy.get('[data-testid="botao-usar-novo-endereco"]').click();

      cy.contains("Preencha todos os campos do endereço").should("be.visible");
      cy.get('[data-testid="radio-endereco-novo"]').should("not.exist");
    });
  });

  it("RN0025 - o novo cartão deve ser de uma bandeira registrada no sistema", () => {
    prepararCenario("rn0025").then(({ livroA, livroB, cliente }) => {
      entrarComo(cliente);
      adicionarLivro(livroA, 1);
      adicionarLivro(livroB, 1);
      irParaPagamento(cliente, "R$ 16.00");

      adicionarCartaoNovo("BandeiraInexistente", false);
      confirmarERejeitar("não é válida");
    });
  });
});

// ======================================================================
describe("Criação de pedido - regras de pagamento", () => {
  it("RN0034 - pagamento com mais de um cartão, respeitando o mínimo de R$ 10,00 por cartão", () => {
    prepararCenario("rn0034a", 2).then(({ livroA, livroB, cliente }) => {
      entrarComo(cliente);
      adicionarLivro(livroA, 1);
      adicionarLivro(livroB, 1);
      irParaPagamento(cliente, "R$ 16.00");

      const [visa, master] = cliente.cartoes;
      cy.get(`[data-testid="checkbox-cartao-${visa.id}"]`).click();
      cy.get(`[data-testid="checkbox-cartao-${master.id}"]`).click();
      cy.get(`[data-testid="input-valor-cartao-${visa.id}"]`).type("60");
      cy.get(`[data-testid="input-valor-cartao-${master.id}"]`).type("34");
      cy.get('[data-testid="aviso-alocacao"]').should("contain", "fecham");

      confirmarEVerificarStatus();
      cy.get('[data-testid="pedido-pagamento-0"]').should("contain", "Visa final 1111").and("contain", "R$ 60.00");
      cy.get('[data-testid="pedido-pagamento-1"]').should("contain", "Mastercard final 4444").and("contain", "R$ 34.00");
    });
  });

  it("Cenário 2 - RN0034 - deve rejeitar cartão com valor abaixo de R$ 10,00 quando não há cupom", () => {
    prepararCenario("rn0034b", 2).then(({ livroA, livroB, cliente }) => {
      entrarComo(cliente);
      adicionarLivro(livroA, 1);
      adicionarLivro(livroB, 1);
      irParaPagamento(cliente, "R$ 16.00");

      const [visa, master] = cliente.cartoes;
      cy.get(`[data-testid="checkbox-cartao-${visa.id}"]`).click();
      cy.get(`[data-testid="checkbox-cartao-${master.id}"]`).click();
      cy.get(`[data-testid="input-valor-cartao-${visa.id}"]`).type("85");
      cy.get(`[data-testid="input-valor-cartao-${master.id}"]`).type("9");

      confirmarERejeitar("valor mínimo para pagamento em cada cartão");
    });
  });

  it("Cenário 3 - RN0035 - com cupom, o cartão pode pagar menos de R$ 10,00 (cupom pelo valor máximo)", () => {
    prepararCenario("rn0035").then(({ livroA, livroB, cliente }) => {
      const codigo = `CY35${Date.now()}`;
      criarCupom(codigo, "Promocional", 90);

      entrarComo(cliente);
      adicionarLivro(livroA, 1);
      adicionarLivro(livroB, 1);
      irParaPagamento(cliente, "R$ 16.00");

      aplicarCupom(codigo);
      cy.get('[data-testid="resumo-cupons"]').should("contain", "R$ 90.00");
      cy.get('[data-testid="resumo-cartao"]').should("contain", "R$ 4.00");

      cy.get(`[data-testid="checkbox-cartao-${cliente.cartoes[0].id}"]`).click();
      confirmarEVerificarStatus();

      cy.get('[data-testid="pedido-pagamento-0"]').should("contain", `Cupom ${codigo}`).and("contain", "R$ 90.00");
      cy.get('[data-testid="pedido-pagamento-1"]').should("contain", "Visa final 1111").and("contain", "R$ 4.00");
    });
  });

  it("Cenário 4 - RN0036 - cupons acima do valor da compra geram cupom de troca com a diferença na aprovação", () => {
    prepararCenario("rn0036a").then(({ livroA, livroB, cliente }) => {
      const sufixo = Date.now();
      const troca = `CYTROCA${sufixo}`;
      const promo = `CYPROMO${sufixo}`;
      criarCupom(troca, "Troca", 60, cliente.id);
      criarCupom(promo, "Promocional", 50);

      entrarComo(cliente);
      adicionarLivro(livroA, 1);
      adicionarLivro(livroB, 1);
      irParaPagamento(cliente, "R$ 16.00");

      aplicarCupom(troca);
      aplicarCupom(promo);
      cy.get('[data-testid="aviso-cupom-troca"]').should("contain", "R$ 16.00"); // 110 - 94
      cy.get('[data-testid="resumo-cartao"]').should("contain", "R$ 0.00");

      confirmarEVerificarStatus().then((pedido) => {
        // o cupom de diferença nasce na aprovação e fica ligado ao pedido
        expect(pedido.cupomTrocaGerado.valor).to.equal(16);
      });
      cy.get('[data-testid="pedido-cupom-troca"]').should("contain", "R$ 16.00");

      // o cupom de troca foi emitido para o cliente
      cy.request("GET", `${API}/Cupons?clienteId=${cliente.id}`).then((resposta) => {
        const emitido = resposta.body.find((c: { tipo: string; valor: number }) => c.tipo === "Troca" && c.valor === 16);
        expect(emitido, "cupom de troca de R$ 16,00").to.exist;
      });
    });
  });

  it("RN0036 - não deve aceitar cupom desnecessário", () => {
    prepararCenario("rn0036b").then(({ livroA, livroB, cliente }) => {
      const sufixo = Date.now();
      const troca = `CYTROCAB${sufixo}`;
      const promo = `CYPROMOB${sufixo}`;
      criarCupom(troca, "Troca", 100, cliente.id); // sozinho já cobre os R$ 94,00
      criarCupom(promo, "Promocional", 30);

      entrarComo(cliente);
      adicionarLivro(livroA, 1);
      adicionarLivro(livroB, 1);
      irParaPagamento(cliente, "R$ 16.00");

      aplicarCupom(troca);
      aplicarCupom(promo);
      confirmarERejeitar("desnecessário");
    });
  });

  it("RN0033 - apenas um cupom promocional por compra", () => {
    prepararCenario("rn0033").then(({ livroA, livroB, cliente }) => {
      const sufixo = Date.now();
      const promoA = `CYPA${sufixo}`;
      const promoB = `CYPB${sufixo}`;
      criarCupom(promoA, "Promocional", 20);
      criarCupom(promoB, "Promocional", 20);

      entrarComo(cliente);
      adicionarLivro(livroA, 1);
      adicionarLivro(livroB, 1);
      irParaPagamento(cliente, "R$ 16.00");

      aplicarCupom(promoA);
      aplicarCupom(promoB);
      cy.get(`[data-testid="checkbox-cartao-${cliente.cartoes[0].id}"]`).click();
      confirmarERejeitar("Apenas um cupom promocional");
    });
  });
});

// ======================================================================
describe("Finalizar compra - validação na operadora e baixa de estoque", () => {
  it("Cenário 1 - RF0038 / RN0038 / RF0053 / RN0028 - compra aprovada com um cartão dá baixa no estoque", () => {
    prepararCenario("cenario1").then(({ livroA, livroB, cliente }) => {
      const estoqueA = livroA.quantidadeEstoque;
      const estoqueB = livroB.quantidadeEstoque;

      entrarComo(cliente);
      adicionarLivro(livroA, 2);
      adicionarLivro(livroB, 1);
      irParaPagamento(cliente, "R$ 18.00"); // região 0 (R$ 12) + 3 unidades x R$ 2
      cy.get('[data-testid="resumo-total"]').should("contain", "R$ 148.00");

      cy.get(`[data-testid="checkbox-cartao-${cliente.cartoes[0].id}"]`).click();
      confirmarEVerificarStatus();
      cy.get('[data-testid="pedido-pagamento-0"]').should("contain", "Visa final 1111").and("contain", "R$ 148.00");

      // a baixa acontece só na aprovação (RN0028)
      estoqueAtual(livroA).should("equal", estoqueA - 2);
      estoqueAtual(livroB).should("equal", estoqueB - 1);
    });
  });

  it("Cenário 5 - RN0037 / RN0038 - compra REPROVADA: sem baixa, cupom liberado e itens de volta ao carrinho", () => {
    prepararCenario("cenario5", 1, "4111111111110000").then(({ livroA, livroB, cliente }) => {
      const estoqueA = livroA.quantidadeEstoque;
      const estoqueB = livroB.quantidadeEstoque;
      const promo = `CYREPROV${Date.now()}`;
      criarCupom(promo, "Promocional", 20);

      entrarComo(cliente);
      adicionarLivro(livroA, 1);
      adicionarLivro(livroB, 1);
      irParaPagamento(cliente, "R$ 16.00");
      aplicarCupom(promo);
      cy.get(`[data-testid="checkbox-cartao-${cliente.cartoes[0].id}"]`).click();

      // a operadora simulada recusa o cartão final 0000
      cy.get('[data-testid="botao-confirmar-pedido"]').click();
      cy.get('[data-testid="pedido-status"]').should("contain", "REPROVADA");
      cy.get('[data-testid="pedido-motivo-reprovacao"]').should("contain", "final 0000");

      cy.get('[data-testid="pedido-numero"]').invoke("text").then((texto) => {
        const id = texto.replace(/\D/g, "");
        cy.request("GET", `${API}/Pedidos/${id}`).then((resposta) => {
          expect(resposta.body.status).to.equal("REPROVADA");
          expect(resposta.body.historico.map((h: { status: string }) => h.status)).to.deep.equal([
            "EM PROCESSAMENTO",
            "REPROVADA",
          ]);
          expect(resposta.body.cupomTrocaGerado).to.equal(null);
        });
      });

      // nada baixou do estoque
      estoqueAtual(livroA).should("equal", estoqueA);
      estoqueAtual(livroB).should("equal", estoqueB);

      // o cupom usado voltou a ficar disponível
      cy.request("GET", `${API}/Cupons?clienteId=${cliente.id}`).then((resposta) => {
        const cupom = resposta.body.find((c: { codigo: string }) => c.codigo === promo);
        expect(cupom, "cupom promocional liberado").to.exist;
        expect(cupom.utilizado).to.equal(false);
      });

      // os itens continuam no carrinho para uma nova tentativa
      cy.get("#notistack-snackbar", { timeout: 10000 }).should("not.exist");
      cy.get('[data-testid="link-nav-carrinho"]').click();
      cy.get(`[data-testid="item-carrinho-${livroA.id}"]`).should("exist");
      cy.get(`[data-testid="item-carrinho-${livroB.id}"]`).should("exist");
    });
  });
});

// ======================================================================
describe("Requisitos não funcionais gerais", () => {
  it("RNF0011 - as consultas respondem em até 1 segundo", () => {
    ["Livros", "Clientes", "Cupons", "Pedidos"].forEach((recurso) => {
      cy.request("GET", `${API}/${recurso}`); // aquecimento da primeira chamada
      cy.request("GET", `${API}/${recurso}`).its("duration").should("be.lessThan", 1000);
    });
  });

  it("RNF0012 - as operações de escrita registram log com data, hora, usuário e dados", () => {
    prepararCenario("rnf0012").then(({ livroA, cliente }) => {
      cy.request("POST", `${API}/Pedidos`, {
        clienteId: cliente.id,
        itens: [{ livroId: livroA.id, quantidade: 1 }],
        enderecoEntregaId: entregaCadastrada(cliente).id,
        cartoes: [{ cartaoId: cliente.cartoes[0].id, valor: 66 }], // R$ 52 + frete R$ 14
        codigosCupons: [],
      }).then((pedido) => {
        expect(pedido.body.status).to.equal("APROVADA");

        cy.request("GET", `${API}/Logs?entidade=Pedido&limite=20`).then((logs) => {
          const doCliente = logs.body.filter((l: { usuario: string }) => l.usuario === `Cliente ${cliente.id}`);
          // criação (EM PROCESSAMENTO) e alteração para APROVADA ficam registradas
          const log = doCliente.find((l: { operacao: string }) => l.operacao === "Inserção");
          expect(log, "log da criação do pedido").to.exist;
          expect(log.dataHora).to.be.a("string");
          expect(log.dados).to.contain("Total");
          expect(doCliente.some((l: { operacao: string }) => l.operacao === "Alteração"), "log da aprovação").to.equal(true);
        });
      });
    });
  });
});