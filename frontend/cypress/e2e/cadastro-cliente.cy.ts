// RF0021 - Cadastrar cliente
// RN0021 - Endereço de cobrança obrigatório
// RN0022 - Endereço de entrega obrigatório

describe("Cadastro de Cliente", () => {
  it("RF0021 - deve cadastrar um cliente com sucesso quando todos os dados obrigatórios são informados", () => {
    cy.visit("http://localhost:5173/cadastro-cliente");

    cy.get('[data-testid="input-nome"]').type("Maria Teste Cypress");
    cy.get('[data-testid="input-email"]').type(`maria.cypress.${Date.now()}@teste.com`);
    cy.get('[data-testid="input-telefone"]').type("11988887777");
    cy.get('[data-testid="input-cpf"]').type(`${Date.now()}`.slice(-11));
    cy.get('[data-testid="input-senha"]').type("Senha@123");
    cy.get('[data-testid="input-data-nascimento"]').type("2000-05-15");

    // Endereço de cobrança (o primeiro endereço já vem com tipoEndereco "Cobranca" por padrão)
    cy.get('[data-testid="botao-adicionar-endereco"]').click();
    cy.get('[data-testid="input-endereco-tag-0"]').type("Casa");
    cy.get('[data-testid="input-endereco-logradouro-0"]').type("Rua Teste");
    cy.get('[data-testid="input-endereco-numero-0"]').type("100");
    cy.get('[data-testid="input-endereco-bairro-0"]').type("Centro");
    cy.get('[data-testid="input-endereco-cidade-0"]').type("Sao Paulo");
    cy.get('[data-testid="input-endereco-estado-0"]').type("SP");
    cy.get('[data-testid="input-endereco-cep-0"]').type("01000-000");

    // Segundo endereço, mudando o tipo para Entrega
    cy.get('[data-testid="botao-adicionar-endereco"]').click();
    cy.get('[data-testid="input-endereco-tag-1"]').type("Trabalho");
    cy.get('[data-testid="select-endereco-tipo-1"]').click();
    cy.contains("li", "Entrega").click();
    cy.get('[data-testid="input-endereco-logradouro-1"]').type("Avenida Teste");
    cy.get('[data-testid="input-endereco-numero-1"]').type("200");
    cy.get('[data-testid="input-endereco-bairro-1"]').type("Bela Vista");
    cy.get('[data-testid="input-endereco-cidade-1"]').type("Sao Paulo");
    cy.get('[data-testid="input-endereco-estado-1"]').type("SP");
    cy.get('[data-testid="input-endereco-cep-1"]').type("01310-000");

    cy.get('[data-testid="botao-submit-cliente"]').click();

    cy.contains("Cadastro realizado").should("be.visible");
  });
});