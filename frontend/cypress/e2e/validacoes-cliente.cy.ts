// RN0021 - Endereço de cobrança obrigatório
// RN0022 - Endereço de entrega obrigatório
// RF0027 - No máximo um cartão preferencial
// RN0025 - Bandeira deve estar registrada no sistema
// Regra implícita - CPF e e-mail únicos (não numerada explicitamente no DRS)

function preencherDadosBasicos(sufixo: string) {
  cy.get('[data-testid="input-nome"]').type(`Teste ${sufixo}`);
  cy.get('[data-testid="input-email"]').type(`teste.${sufixo}.${Date.now()}@teste.com`);
  cy.get('[data-testid="input-telefone"]').type("11988887777");
  cy.get('[data-testid="input-cpf"]').type(`${Date.now()}`.slice(-11));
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

describe("Validações de regra de negócio - Cliente", () => {
  beforeEach(() => {
    cy.visit("http://localhost:5173/cadastro-cliente");
  });

  it("RN0021 - deve rejeitar cadastro sem endereço de cobrança", () => {
    preencherDadosBasicos("rn0021");
    preencherEndereco(0, "Entrega"); // só endereço de entrega, nenhum de cobrança

    cy.get('[data-testid="botao-submit-cliente"]').click();

    cy.contains("Cobrança e um de Entrega").should("be.visible");
  });

  it("RN0022 - deve rejeitar cadastro sem endereço de entrega", () => {
    preencherDadosBasicos("rn0022");
    preencherEndereco(0, "Cobranca"); // só endereço de cobrança (padrão), nenhum de entrega

    cy.get('[data-testid="botao-submit-cliente"]').click();

    cy.contains("Cobrança e um de Entrega").should("be.visible");
  });

  it("RF0027 - deve rejeitar cadastro com mais de um cartão preferencial", () => {
    preencherDadosBasicos("rf0027");
    preencherEndereco(0, "Cobranca");
    preencherEndereco(1, "Entrega");
    preencherCartao(0, "Visa", true);
    preencherCartao(1, "Mastercard", true);

    cy.get('[data-testid="botao-submit-cliente"]').click();

    cy.contains("Apenas um cartão pode ser marcado como preferencial").should("be.visible");
  });

  it("RN0025 - deve rejeitar cartão com bandeira não registrada no sistema", () => {
    preencherDadosBasicos("rn0025");
    preencherEndereco(0, "Cobranca");
    preencherEndereco(1, "Entrega");
    preencherCartao(0, "BandeiraInexistente", false);

    cy.get('[data-testid="botao-submit-cliente"]').click();

    cy.contains("não é válida").should("be.visible");
  });

  it("Regra implícita - deve rejeitar cadastro com CPF já utilizado por outro cliente", () => {
    const cpfDuplicado = `${Date.now()}`.slice(-11);

    // Primeiro cadastro, com sucesso
    preencherDadosBasicos("cpf-original");
    cy.get('[data-testid="input-cpf"]').clear().type(cpfDuplicado);
    preencherEndereco(0, "Cobranca");
    preencherEndereco(1, "Entrega");
    cy.get('[data-testid="botao-submit-cliente"]').click();
    cy.contains("Cadastro realizado").should("be.visible");

    // Segundo cadastro, mesmo CPF, e-mail diferente
    cy.visit("http://localhost:5173/cadastro-cliente");
    preencherDadosBasicos("cpf-duplicado");
    cy.get('[data-testid="input-cpf"]').clear().type(cpfDuplicado);
    preencherEndereco(0, "Cobranca");
    preencherEndereco(1, "Entrega");
    cy.get('[data-testid="botao-submit-cliente"]').click();

    cy.contains("Já existe um cliente com este CPF").should("be.visible");
  });

  it("Regra implícita - deve rejeitar cadastro com e-mail já utilizado por outro cliente", () => {
    const emailDuplicado = `email.duplicado.${Date.now()}@teste.com`;

    // Primeiro cadastro, com sucesso
    cy.get('[data-testid="input-nome"]').type("Teste Email Original");
    cy.get('[data-testid="input-email"]').type(emailDuplicado);
    cy.get('[data-testid="input-telefone"]').type("11988887777");
    cy.get('[data-testid="input-cpf"]').type(`${Date.now()}`.slice(-11));
    cy.get('[data-testid="input-senha"]').type("Senha@123");
    cy.get('[data-testid="input-data-nascimento"]').type("2000-05-15");
    preencherEndereco(0, "Cobranca");
    preencherEndereco(1, "Entrega");
    cy.get('[data-testid="botao-submit-cliente"]').click();
    cy.contains("Cadastro realizado").should("be.visible");

    // Segundo cadastro, mesmo e-mail, CPF diferente
    cy.visit("http://localhost:5173/cadastro-cliente");
    cy.get('[data-testid="input-nome"]').type("Teste Email Duplicado");
    cy.get('[data-testid="input-email"]').type(emailDuplicado);
    cy.get('[data-testid="input-telefone"]').type("11988887777");
    cy.get('[data-testid="input-cpf"]').type(`${Date.now()}`.slice(-11));
    cy.get('[data-testid="input-senha"]').type("Senha@123");
    cy.get('[data-testid="input-data-nascimento"]').type("2000-05-15");
    preencherEndereco(0, "Cobranca");
    preencherEndereco(1, "Entrega");
    cy.get('[data-testid="botao-submit-cliente"]').click();

    cy.contains("Já existe um cliente com este e-mail").should("be.visible");
  });
});