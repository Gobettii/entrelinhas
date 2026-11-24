# Widget de chat flutuante (RNF0044)

Botão redondo no canto inferior direito que abre um painel com a mesma conversa da página `/assistente`.
Usa a mesma API (`GET/POST /api/chat/{clienteId}/mensagens`, feedback e preferências) e a mesma lógica
(`src/hooks/useChat.ts`). Nada mudou no backend, no modelo nem no banco.

## Onde aparece

Só para o perfil cliente logado. Não aparece:

- sem login (visitante);
- para o administrador;
- em `/entrar`;
- em `/assistente` (para não ter dois chats na mesma tela);
- em `/carrinho` e `/checkout/*` (telas de compra, para não cobrir botões de ação).

Aberto/fechado fica só em memória. Fechar o painel não apaga a conversa. Ao sair de uma tela onde o widget
some (por exemplo, `/assistente`), ele volta fechado e relê o histórico do servidor, então o que foi
perguntado na página aparece no widget e vice-versa.

## data-testid (prefixo `widget-chat-`, os da página continuam `chat-`)

`widget-chat-botao`, `widget-chat-painel`, `widget-chat-fechar`, `widget-chat-tela-cheia`, `widget-chat-lista`,
`widget-chat-mensagem-cliente`, `widget-chat-mensagem-assistente`, `widget-chat-livro-card`, `widget-chat-input`,
`widget-chat-contador`, `widget-chat-enviar`, `widget-chat-carregando`, `widget-chat-feedback-util`,
`widget-chat-feedback-nao-util`, `widget-chat-feedback-confirmacao`, `widget-chat-erro`, `widget-chat-sugestao`,
`widget-chat-salvar-preferencia`, `widget-chat-preferencia-confirmacao`.

## Teste automatizado

`frontend/cypress/e2e/chat-widget.cy.ts`, com a API apontada para o `entrelinhas_ia` e o Ollama no ar.
Usa o cliente S010 (nunca S001/S002) e grava uma pergunta e uma resposta no chat dele a cada execução.
Não avalia respostas (sem feedback de teste). A regra "não aparece para o admin" não é coberta, porque o
`entrelinhas_ia` não tem administrador.

```powershell
cd frontend
Remove-Item Env:ELECTRON_RUN_AS_NODE -ErrorAction SilentlyContinue
& node .\node_modules\cypress\bin\cypress run --spec cypress/e2e/chat-widget.cy.ts
```

## Pendente para depois da entrega

O widget fica sobre todas as telas do cliente, exceto as listadas acima. As specs antigas que rodam logadas
como cliente **não foram rodadas** com o widget, porque exigem a API no banco normal (`entrelinhas`) e o
ambiente da apresentação não podia mudar. Rodar depois da entrega, com a API no banco normal:

- `pedido.cy.ts`, `venda-completa.cy.ts`, `compra-multiplos-pagamentos.cy.ts`, `compra-cupom-gerado.cy.ts`,
  `carrinho-bloqueio.cy.ts`, `troca.cy.ts`, `admin-pedidos.cy.ts`;
- as de cliente: `perfil-cliente.cy.ts`, `cadastro-cliente.cy.ts`, `gerenciamento-cliente.cy.ts`,
  `validacoes-cliente.cy.ts`;
- com admin: a regra "o widget não aparece para o administrador" (logar como `admin@entrelinhas.com` e
  conferir que `widget-chat-botao` não existe).

Se alguma falhar com "element is covered by another element" apontando para `widget-chat-botao`, a tela
dela deve entrar na lista de telas sem widget (`ocultoNaRota` em `src/components/ChatWidget.tsx`).
