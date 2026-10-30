// Análise de vendas por categoria (entrega de 10/11/2026)
// RF0055 (histórico por período) | RF0056 (fim não anterior ao início) | RF0057 (categorias para comparação)
// RN0071 (agrupamento por mês) | RN0072 (1 a 24 meses) | RN0073 (mês sem venda = R$ 0,00) | RNF0011 (até 1 s)
// Critério do professor: só compras ENTREGUE entram no cálculo (o DRS, na RN0074, incluiria APROVADA e EM TRANSPORTE).
// Massa de dados: POST /api/dev/seed-analise (só em Development, idempotente).

export {}; // torna o arquivo um módulo, para não colidir com as declarações de outros specs

const API = "http://localhost:5128/api";
const APP = "http://localhost:5173";
const EMAIL_ADMIN = "admin@entrelinhas.com";

interface Livro {
  id: number;
  titulo: string;
  categoria: string;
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
}

interface Analise {
  inicio: string;
  fim: string;
  meses: string[];
  series: { categoria: string; valores: number[] }[];
}

interface Seed {
  inicio: string;
  fim: string;
  categorias: string[];
  esperado: Record<string, Record<string, number>>;
}

// ---------- Preparação de dados (via API) ----------

function seedAnalise() {
  return cy.request("POST", `${API}/dev/seed-analise`).then((r) => r.body as Seed);
}

// Mês corrente (yyyy-MM) no horário de Brasília, o mesmo critério da API
function mesAtual() {
  return new Intl.DateTimeFormat("en-CA", { timeZone: "America/Sao_Paulo", year: "numeric", month: "2-digit" })
    .format(new Date());
}

// categorias=A&categorias=B (o qs do cy.request não repete o parâmetro)
function consultar(inicio: string, fim: string, categorias: string[]) {
  const parametros = new URLSearchParams({ inicio, fim });
  categorias.forEach((c) => parametros.append("categorias", c));
  return cy.request({
    method: "GET",
    url: `${API}/analise/vendas?${parametros.toString()}`,
    failOnStatusCode: false,
  });
}

function valoresDe(analise: Analise, categoria: string) {
  return analise.series.find((s) => s.categoria === categoria)!.valores;
}

// Categoria fixa dos testes de análise: os testes conferem a diferença antes/depois da ação,
// então a lista de categorias não cresce a cada execução. Custo 20 -> R$ 26,00.
const CATEGORIA_TESTE = "Cypress Análise";

function valorNoMes(mes: string) {
  return consultar(mes, mes, [CATEGORIA_TESTE]).then((r) => valoresDe(r.body as Analise, CATEGORIA_TESTE)[0]);
}

function criarLivroDaAnalise(rotulo: string) {
  const sufixo = Date.now();
  return cy
    .request("POST", `${API}/Livros`, {
      autor: "Autor Cypress",
      categoria: CATEGORIA_TESTE,
      ano: 2024,
      titulo: `Livro Análise ${rotulo} ${sufixo}`,
      editora: "Editora Cypress",
      edicao: "1",
      isbn: `978${sufixo}`.slice(0, 13),
      numeroPaginas: 200,
      sinopse: "Livro de teste da análise de vendas",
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
          quantidade: 30,
          valorCusto: 20,
          fornecedor: "Fornecedor Cypress",
          dataEntrada: "2026-10-04",
        })
        .then((entrada) => entrada.body as Livro)
    );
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

// Cartão terminado em 0000 é recusado pela operadora simulada (compra REPROVADA)
function criarCliente(rotulo: string, numeroCartao = "4111111111111111") {
  const sufixo = Date.now();
  return cy
    .request("POST", `${API}/Clientes`, dadosCliente(`Cliente Análise ${rotulo} ${sufixo}`, `cliente.analise.${rotulo}.${sufixo}@teste.com`, numeroCartao))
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

// Compra pela API (data da compra = agora), paga com o cartão do cliente; frete da região 0
function comprar(cliente: Cliente, livro: Livro, quantidade: number) {
  return cy
    .request("POST", `${API}/Pedidos`, {
      clienteId: cliente.id,
      itens: [{ livroId: livro.id, quantidade }],
      enderecoEntregaId: cliente.enderecos.find((e) => e.tipoEndereco === "Entrega")!.id,
      cartoes: [{ cartaoId: cliente.cartoes[0].id, valor: livro.precoVenda * quantidade + 12 + 2 * quantidade }],
      codigosCupons: [],
    })
    .then((resposta) => resposta.body as Pedido);
}

function despachar(pedido: Pedido) {
  return cy.request("PUT", `${API}/Pedidos/${pedido.id}/despachar`);
}

function entregar(pedido: Pedido) {
  despachar(pedido);
  return cy.request("PUT", `${API}/Pedidos/${pedido.id}/entregar`);
}

// ---------- Ações de interface ----------

function entrarComo(email: string) {
  cy.contains(email)
    .parents(".MuiCard-root")
    .within(() => {
      cy.contains("Entrar").click();
    });
}

// ======================================================================
describe("Análise de vendas - consulta por categoria e período", () => {
  it("Cenário 1 - RF0055 / RN0071 / RN0073 - uma categoria em período válido: valores mensais iguais às vendas ENTREGUE da massa", () => {
    seedAnalise().then((seed) => {
      consultar("2026-01", "2026-06", ["Fantasia"]).then((resposta) => {
        expect(resposta.status).to.equal(200);
        const analise = resposta.body as Analise;
        expect(analise.meses).to.deep.equal(["2026-01", "2026-02", "2026-03", "2026-04", "2026-05", "2026-06"]);
        expect(analise.series).to.have.length(1);

        const esperado = analise.meses.map((m) => seed.esperado["Fantasia"][m] ?? 0);
        expect(valoresDe(analise, "Fantasia")).to.deep.equal(esperado);
      });

      // RN0073: mês sem venda vale R$ 0,00 (Poesia não vende em 2026-02 e 2026-06)
      consultar("2026-01", "2026-06", ["Poesia"]).then((resposta) => {
        const valores = valoresDe(resposta.body as Analise, "Poesia");
        expect(valores[1], "Poesia em 2026-02").to.equal(0);
        expect(valores[5], "Poesia em 2026-06").to.equal(0);
        expect(seed.esperado["Poesia"]["2026-02"], "massa sem Poesia em 2026-02").to.equal(undefined);
      });
    });
  });

  it("Cenário 5 - compra com status diferente de ENTREGUE não é contabilizada", () => {
    criarLivroDaAnalise("status").then((livro) => {
      criarCliente("status").then((cliente) => {
        criarCliente("reprovado", "4111111111110000").then((reprovado) => {
          const mes = mesAtual();
          valorNoMes(mes).as("antes");

          // Uma única compra ENTREGUE: 1 x R$ 26,00
          comprar(cliente, livro, 1).then((pedido) => entregar(pedido));

          // APROVADA, EM TRANSPORTE e REPROVADA não entram
          comprar(cliente, livro, 2).its("status").should("equal", "APROVADA");
          comprar(cliente, livro, 3).then((pedido) => despachar(pedido)).its("body.status").should("equal", "EM TRANSPORTE");
          comprar(reprovado, livro, 4).its("status").should("equal", "REPROVADA");

          // Uma compra que foi ENTREGUE e saiu desse status (troca da compra inteira) deixa de contar
          comprar(cliente, livro, 5).then((pedido) => {
            entregar(pedido);
            cy.request("POST", `${API}/Trocas`, {
              pedidoId: pedido.id, clienteId: cliente.id, tipo: "Compra", itens: [], motivo: "Teste da análise",
            });
            cy.request("GET", `${API}/Pedidos/${pedido.id}`).its("body.status").should("equal", "EM TROCA");
          });

          // Só a compra ENTREGUE soma: 1 x R$ 26,00
          cy.get<number>("@antes").then((antes) => {
            valorNoMes(mes).should("equal", antes + livro.precoVenda * 1);
          });
        });
      });
    });
  });

  it("Cenário 6 - RF0039 / RF0040 - compra que passa a ENTREGUE pelo fluxo do administrador aparece na consulta seguinte", () => {
    criarLivroDaAnalise("entrega").then((livro) => {
      obterOuCriarAdmin().then((admin) => {
        criarCliente("entrega").then((cliente) => {
          const mes = mesAtual();
          valorNoMes(mes).as("antes");
          comprar(cliente, livro, 2).then((pedido) => {
            expect(pedido.status).to.equal("APROVADA");

            // Antes da entrega a compra não conta
            cy.get<number>("@antes").then((antes) => {
              valorNoMes(mes).should("equal", antes);
            });

            // Fluxo real do administrador: despachar e confirmar a entrega
            cy.visit(`${APP}/entrar`);
            entrarComo(admin.email);
            cy.get('[data-testid="input-busca-pedidos"]').type(cliente.nome);
            cy.get(`[data-testid="botao-despachar-${pedido.id}"]`).click();
            cy.get(`[data-testid="status-pedido-${pedido.id}"]`).should("contain", "EM TRANSPORTE");
            cy.get(`[data-testid="botao-confirmar-entrega-${pedido.id}"]`).click();
            cy.get(`[data-testid="status-pedido-${pedido.id}"]`).should("contain", "ENTREGUE");

            // A consulta seguinte já inclui a compra: 2 x R$ 26,00
            cy.get<number>("@antes").then((antes) => {
              valorNoMes(mes).should("equal", antes + livro.precoVenda * 2);
            });
          });
        });
      });
    });
  });

  it("Cenário 8 - RNF0011 - a consulta responde em até 1 segundo", () => {
    seedAnalise().then((seed) => {
      const categorias = [...seed.categorias, "Teste"];
      consultar(seed.inicio, seed.fim, categorias); // aquecimento da primeira chamada
      consultar(seed.inicio, seed.fim, categorias).then((resposta) => {
        expect(resposta.status).to.equal(200);
        expect(resposta.duration, "tempo da consulta (ms)").to.be.lessThan(1000);
        expect((resposta.body as Analise).series).to.have.length(categorias.length);
      });
      cy.request("GET", `${API}/categorias`).its("duration").should("be.lessThan", 1000);
    });
  });

  it("RF0056 / RN0072 / RF0057 - a API recusa período inválido e consulta sem categoria", () => {
    consultar("2026-06", "2026-01", ["Fantasia"]).then((r) => {
      expect(r.status).to.equal(400);
      expect(r.body).to.contain("não pode ser anterior");
    });
    consultar("2024-01", "2026-01", ["Fantasia"]).then((r) => {
      expect(r.status).to.equal(400);
      expect(r.body).to.contain("de 1 a 24 meses");
    });
    consultar("2025-02", "2027-01", ["Fantasia"]).its("status").should("equal", 200); // exatamente 24 meses
    consultar("2026-01", "2026-01", ["Fantasia"]).its("status").should("equal", 200); // 1 mês
    consultar("2026-01", "2026-02", []).then((r) => {
      expect(r.status).to.equal(400);
      expect(r.body).to.contain("ao menos uma categoria");
    });
    consultar("2026-01", "2026-02", [""]).then((r) => {
      expect(r.status, "categoria em branco").to.equal(400);
      expect(r.body).to.contain("ao menos uma categoria");
    });
  });
});
