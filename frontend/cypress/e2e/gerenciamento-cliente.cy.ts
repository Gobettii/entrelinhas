// RF0022 - Alterar cliente
// RF0024 - Consulta de clientes (busca por nome, CPF, e-mail; isolados e combinados; filtro por status; busca sem resultado)
// RF0023 - Inativar cliente (sem excluir)
// Reativação - par lógico da inativação

const EMAIL_ADMIN = "admin@entrelinhas.com";

function criarClienteViaApiGerenciamento(nome: string, email?: string) {
  const sufixo = Date.now();
  return cy
    .request("POST", "http://localhost:5128/api/Clientes", {
      nome,
      genero: "Masculino",
      dataNascimento: "1990-01-01",
      cpf: `${sufixo}`.slice(-11),
      email: email ?? `${nome.replace(/\s/g, ".").toLowerCase()}.${sufixo}@teste.com`,
      senha: "Senha@123",
      confirmarSenha: "Senha@123",
      telefoneTipo: "Celular",
      telefoneDdd: "11",
      telefoneNumero: "988887777",
      enderecos: [
        {
          nome: "Casa",
          tipoEndereco: "Cobranca",
          tipoLogradouro: "Rua",
          tipoDeResidencia: "Casa",
          logradouro: "Rua Teste",
          numero: "100",
          complemento: "",
          bairro: "Centro",
          cidade: "Sao Paulo",
          estado: "SP",
          cep: "01000-000",
          pais: "Brasil",
          observacao: "",
        },
        {
          nome: "Trabalho",
          tipoEndereco: "Entrega",
          tipoLogradouro: "Avenida",
          tipoDeResidencia: "Comercial",
          logradouro: "Avenida Teste",
          numero: "200",
          complemento: "",
          bairro: "Bela Vista",
          cidade: "Sao Paulo",
          estado: "SP",
          cep: "01310-000",
          pais: "Brasil",
          observacao: "",
        },
      ],
      cartoesCredito: [],
    })
    .then((resposta) => resposta.body);
}

// Garante que existe um cliente com o e-mail fixo de admin: tenta criar,
// e se o e-mail já estiver em uso (400), busca o admin já existente.
function obterOuCriarAdmin() {
  return cy
    .request({
      method: "POST",
      url: "http://localhost:5128/api/Clientes",
      failOnStatusCode: false,
      body: {
        nome: `Admin Entrelinhas ${Date.now()}`,
        genero: "Masculino",
        dataNascimento: "1990-01-01",
        cpf: `${Date.now()}`.slice(-11),
        email: EMAIL_ADMIN,
        senha: "Senha@123",
        confirmarSenha: "Senha@123",
        telefoneTipo: "Celular",
        telefoneDdd: "11",
        telefoneNumero: "988887777",
        enderecos: [
          {
            nome: "Casa",
            tipoEndereco: "Cobranca",
            tipoLogradouro: "Rua",
            tipoDeResidencia: "Casa",
            logradouro: "Rua Admin",
            numero: "1",
            complemento: "",
            bairro: "Centro",
            cidade: "Sao Paulo",
            estado: "SP",
            cep: "01000-000",
            pais: "Brasil",
            observacao: "",
          },
          {
            nome: "Trabalho",
            tipoEndereco: "Entrega",
            tipoLogradouro: "Avenida",
            tipoDeResidencia: "Comercial",
            logradouro: "Avenida Admin",
            numero: "1",
            complemento: "",
            bairro: "Bela Vista",
            cidade: "Sao Paulo",
            estado: "SP",
            cep: "01310-000",
            pais: "Brasil",
            observacao: "",
          },
        ],
        cartoesCredito: [],
      },
    })
    .then((resposta) => {
      if (resposta.status === 200) {
        return resposta.body;
      }
      // e-mail já existe: busca o admin que já foi criado numa execução anterior
      return cy.request("GET", "http://localhost:5128/api/Clientes").then((listaResposta) => {
        return listaResposta.body.find((c: { email: string }) => c.email === EMAIL_ADMIN);
      });
    });
}

// Loga como o admin (reaproveitado ou recém-criado) e navega até /clientes
// usando um link real da NavBar (nunca cy.visit direto, pois a sessão só existe em memória React).
function entrarComoAdminENavegarParaClientes() {
  return obterOuCriarAdmin().then((admin: { nome: string }) => {
    cy.visit("http://localhost:5173/entrar");
    cy.contains(admin.nome)
      .parents(".MuiCard-root")
      .within(() => {
        cy.contains("Entrar").click();
      });

    cy.get('[data-testid="link-nav-clientes"]').click();
    cy.url().should("include", "/clientes");
  });
}

describe("Gerenciamento de Cliente (Admin)", () => {
  it("RF0022 - deve alterar os dados de um cliente existente", () => {
    criarClienteViaApiGerenciamento("Cliente Para Alterar").then((cliente) => {
      cy.visit(`http://localhost:5173/clientes/editar/${cliente.id}`);

      cy.get('[data-testid="input-nome"]').clear().type("Cliente Alterado Com Sucesso");
      cy.get('[data-testid="botao-submit-cliente"]').click();

      cy.contains("Cliente alterado com sucesso").should("be.visible");
    });
  });

  it("RF0024 - deve consultar/buscar um cliente pelo nome (filtro isolado)", () => {
    criarClienteViaApiGerenciamento("Cliente Para Buscar").then((cliente) => {
      entrarComoAdminENavegarParaClientes();

      cy.get('[data-testid="input-busca-cliente"]').type(cliente.nome);

      cy.get(`[data-testid="linha-cliente-${cliente.id}"]`).should("be.visible");
      cy.get(`[data-testid="linha-cliente-${cliente.id}"]`).should("contain", cliente.nome);
    });
  });

  it("RF0024 - deve buscar um cliente pelo CPF (filtro isolado)", () => {
    criarClienteViaApiGerenciamento("Cliente Busca Por Cpf").then((cliente) => {
      entrarComoAdminENavegarParaClientes();

      cy.get('[data-testid="input-busca-cliente"]').type(cliente.cpf);

      cy.get(`[data-testid="linha-cliente-${cliente.id}"]`).should("be.visible");
      cy.get(`[data-testid="linha-cliente-${cliente.id}"]`).should("contain", cliente.nome);
    });
  });

  it("RF0024 - deve buscar um cliente pelo e-mail (filtro isolado)", () => {
    criarClienteViaApiGerenciamento("Cliente Busca Por Email").then((cliente) => {
      entrarComoAdminENavegarParaClientes();

      cy.get('[data-testid="input-busca-cliente"]').type(cliente.email);

      cy.get(`[data-testid="linha-cliente-${cliente.id}"]`).should("be.visible");
      cy.get(`[data-testid="linha-cliente-${cliente.id}"]`).should("contain", cliente.nome);
    });
  });

  it("RF0024 - deve combinar busca textual e filtro de status (forma combinada)", () => {
    const sufixoComum = `Combinado${Date.now()}`;
    // Dois clientes com um trecho de nome em comum, um ativo e um inativado antes da busca
    cy.wrap(null).then(() => {
      return criarClienteViaApiGerenciamento(`Cliente ${sufixoComum} Ativo`).then((clienteAtivo) => {
      return criarClienteViaApiGerenciamento(`Cliente ${sufixoComum} Inativo`).then((clienteInativo) => {
          return cy.request("PATCH", `http://localhost:5128/api/Clientes/${clienteInativo.id}/inativar`).then(() => {
            entrarComoAdminENavegarParaClientes();

            // Filtro isolado por nome: os dois clientes aparecem (combinam o texto comum)
            cy.get('[data-testid="input-busca-cliente"]').type(sufixoComum);
            cy.get(`[data-testid="linha-cliente-${clienteAtivo.id}"]`).should("exist");
            cy.get(`[data-testid="linha-cliente-${clienteInativo.id}"]`).should("exist");

            // Combinando o mesmo texto com o filtro de status "Ativos": só o ativo permanece
            cy.get('[data-testid="select-filtro-status"]').click();
            cy.contains("li", "Ativos").click();
            cy.get(`[data-testid="linha-cliente-${clienteAtivo.id}"]`).should("exist");
            cy.get(`[data-testid="linha-cliente-${clienteInativo.id}"]`).should("not.exist");
          });
        });
      });
    });
  });

  it("RF0023 - deve inativar um cliente sem excluí-lo do sistema", () => {
    criarClienteViaApiGerenciamento("Cliente Para Inativar").then((cliente) => {
      entrarComoAdminENavegarParaClientes();
      cy.get('[data-testid="input-busca-cliente"]').type(cliente.nome);

      cy.get(`[data-testid="chip-status-${cliente.id}"]`).should("contain", "Ativo");

      cy.get(`[data-testid="botao-inativar-${cliente.id}"]`).click();

      cy.get(`[data-testid="chip-status-${cliente.id}"]`).should("contain", "Inativo");

      cy.get(`[data-testid="linha-cliente-${cliente.id}"]`).should("exist");
      cy.get(`[data-testid="linha-cliente-${cliente.id}"]`).should("contain", cliente.nome);
    });
  });

  it("Reativação - deve reativar um cliente previamente inativado", () => {
    criarClienteViaApiGerenciamento("Cliente Para Reativar").then((cliente) => {
      entrarComoAdminENavegarParaClientes();
      cy.get('[data-testid="input-busca-cliente"]').type(cliente.nome);

      cy.get(`[data-testid="botao-inativar-${cliente.id}"]`).click();
      cy.get(`[data-testid="chip-status-${cliente.id}"]`).should("contain", "Inativo");

      cy.get(`[data-testid="botao-ativar-${cliente.id}"]`).click();
      cy.get(`[data-testid="chip-status-${cliente.id}"]`).should("contain", "Ativo");
    });
  });

  it("RF0024 - deve filtrar a listagem por status (ativos/inativos)", () => {
    criarClienteViaApiGerenciamento("Cliente Filtro Status").then((cliente) => {
      entrarComoAdminENavegarParaClientes();
      cy.get('[data-testid="input-busca-cliente"]').type(cliente.nome);

      cy.get('[data-testid="select-filtro-status"]').click();
      cy.contains("li", "Ativos").click();
      cy.get(`[data-testid="linha-cliente-${cliente.id}"]`).should("exist");

      cy.get(`[data-testid="botao-inativar-${cliente.id}"]`).click();

      cy.get(`[data-testid="linha-cliente-${cliente.id}"]`).should("not.exist");

      cy.get('[data-testid="select-filtro-status"]').click();
      cy.contains("li", "Inativos").click();
      cy.get(`[data-testid="linha-cliente-${cliente.id}"]`).should("exist");
    });
  });

  it("RF0024 - deve exibir mensagem quando a busca não encontra nenhum cliente", () => {
    entrarComoAdminENavegarParaClientes();

    cy.get('[data-testid="input-busca-cliente"]').type("ClienteQueDefinitivamenteNaoExiste12345");

    cy.contains("Nenhum cliente encontrado").should("be.visible");
  });
});