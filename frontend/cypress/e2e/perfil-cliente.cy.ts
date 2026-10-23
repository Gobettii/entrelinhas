// RF0026 - Associar diversos endereços de entrega ao cadastro de um cliente

function criarClienteViaApi(nome: string) {
  const sufixo = Date.now();
  return cy
    .request("POST", "http://localhost:5128/api/Clientes", {
      nome,
      genero: "Masculino",
      dataNascimento: "1990-01-01",
      cpf: `${sufixo}`.slice(-11),
      email: `${nome.replace(/\s/g, ".").toLowerCase()}.${sufixo}@teste.com`,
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

describe("Perfil do Cliente", () => {
  it("RF0026 - deve adicionar um novo endereço de entrega ao perfil do cliente logado", () => {
    criarClienteViaApi(`Cliente Perfil Endereco ${Date.now()}`).then((cliente) => {
      cy.visit("http://localhost:5173/entrar");
      cy.contains(cliente.nome)
        .parents(".MuiCard-root")
        .within(() => {
          cy.contains("Entrar").click();
        });

      // Navegação client-side, via menu do usuário — preserva a sessão em memória
      cy.get('[data-testid="botao-menu-usuario"]').click();
      cy.get('[data-testid="menu-item-meu-perfil"]').click();

      cy.contains("Adicionar novo endereço").click();
      cy.get('input[name="tag"]').type("Casa de Praia");
      cy.get('input[name="logradouro"]').type("Rua da Praia");
      cy.get('input[name="numero"]').type("50");
      cy.get('input[name="bairro"]').type("Litoral");
      cy.get('input[name="cidade"]').type("Santos");
      cy.get('input[name="estado"]').type("SP");
      cy.get('input[name="cep"]').type("11000-000");
      cy.contains("Salvar endereço").click();

      cy.contains("Endereço adicionado").should("be.visible");
      cy.contains("Casa de Praia").should("be.visible");

      // Confirma explicitamente, via API, que o endereço foi salvo como Entrega — RF0026
      cy.request("GET", `http://localhost:5128/api/Clientes/${cliente.id}`).then((resposta) => {
        const enderecoNovo = resposta.body.enderecos.find((e: { nome: string }) => e.nome === "Casa de Praia");
        expect(enderecoNovo).to.exist;
        expect(enderecoNovo.tipoEndereco).to.equal("Entrega");
      });
    });
  });
});