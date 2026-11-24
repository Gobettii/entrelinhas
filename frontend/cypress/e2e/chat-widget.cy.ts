/// <reference types="cypress" />

// RNF0044 (IA): widget de chat flutuante.
// Roda com a API apontada para o banco entrelinhas_ia (seed do chatbot) e o Ollama no ar.
// Cliente fixo S010 (nunca S001/S002, que são da apresentação). Grava mensagens no chat do S010.
// Não avalia respostas (Útil/Não útil), para não gerar feedback de teste.
// Regra do admin: o entrelinhas_ia não tem administrador, então ela não é coberta aqui.

export {}; // módulo próprio: as outras specs também declaram APP

const APP = "http://localhost:5173";
const NOME_S010 = "João Pedro Alves";
const TIMEOUT_MODELO = 130_000;

function entrarComoS010() {
  cy.visit(`${APP}/entrar`);
  cy.contains(".MuiCard-root", NOME_S010).contains("button", "Entrar").click();
  cy.location("pathname").should("eq", "/");
}

describe("Widget do assistente de leitura (RNF0044)", () => {
  it("não aparece sem login", () => {
    cy.visit(`${APP}/cadastro-cliente`);
    cy.get("input").should("exist");
    cy.get('[data-testid="widget-chat-botao"]').should("not.exist");

    cy.visit(`${APP}/entrar`);
    cy.contains(NOME_S010).should("be.visible");
    cy.get('[data-testid="widget-chat-botao"]').should("not.exist");
  });

  it("aparece para o cliente e some na página /assistente", () => {
    entrarComoS010();
    cy.get('[data-testid="widget-chat-botao"]')
      .should("be.visible")
      .and("have.attr", "aria-label", "Abrir assistente de leitura");

    cy.get('[data-testid="link-nav-assistente"]').click();
    cy.get('[data-testid="chat-pagina"]').should("be.visible");
    cy.get('[data-testid="widget-chat-botao"]').should("not.exist");

    cy.get('[data-testid="link-nav-catalogo"]').click();
    cy.get('[data-testid="widget-chat-botao"]').should("be.visible");
  });

  it("abre, pergunta, mostra a resposta e mantém a conversa ao fechar e reabrir", () => {
    entrarComoS010();

    cy.get('[data-testid="widget-chat-botao"]').click();
    cy.get('[data-testid="widget-chat-painel"]').should("be.visible").and("have.attr", "role", "dialog");
    cy.get('[data-testid="widget-chat-input"]').should("be.enabled").and("have.focus");

    cy.get('[data-testid="widget-chat-lista"]').then(($lista) => {
      const antes = $lista.find('[data-testid="widget-chat-mensagem-assistente"]').length;
      const pergunta = "Qual livro você me recomenda hoje?";

      cy.get('[data-testid="widget-chat-input"]').type(pergunta);
      cy.get('[data-testid="widget-chat-contador"]').should("have.text", `${pergunta.length}/300`);
      cy.get('[data-testid="widget-chat-input"]').type("{enter}");
      cy.get('[data-testid="widget-chat-carregando"]').should("be.visible");

      cy.get('[data-testid="widget-chat-mensagem-assistente"]', { timeout: TIMEOUT_MODELO })
        .should("have.length", antes + 1);
      cy.get('[data-testid="widget-chat-carregando"]').should("not.exist");
      cy.get('[data-testid="widget-chat-mensagem-cliente"]').last().should("contain.text", pergunta);
      cy.get('[data-testid="widget-chat-mensagem-assistente"]').last().invoke("text").should("not.be.empty");

      cy.get('[data-testid="widget-chat-mensagem-assistente"]').last().invoke("text").then((resposta) => {
        cy.get('[data-testid="widget-chat-fechar"]').click();
        cy.get('[data-testid="widget-chat-painel"]').should("not.be.visible");
        cy.get('[data-testid="widget-chat-botao"]').should("have.focus");

        cy.get('[data-testid="widget-chat-botao"]').click();
        cy.get('[data-testid="widget-chat-painel"]').should("be.visible");
        cy.get('[data-testid="widget-chat-mensagem-assistente"]').should("have.length", antes + 1);
        cy.get('[data-testid="widget-chat-mensagem-assistente"]').last().should("have.text", resposta);
      });
    });
  });
});
