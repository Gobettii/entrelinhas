# Passo 7: tela do chat de recomendação (frontend)

Cole o bloco abaixo na extensão do Claude Code. Ela deve primeiro **ler e propor**, sem alterar nada, como nos passos anteriores.

```
Contexto: projeto Entrelinhas (RNF0044 (IA), chatbot de recomendação de livros). O backend do chat já existe e
está testado. Agora vamos criar a tela no frontend (React + TypeScript + Vite + MUI).
Não altere o backend. Não crie testes Cypress ainda (será no Passo 8).

ETAPA 1: LEIA E PROPONHA (não altere nada ainda)
1. Leia a estrutura do frontend: rotas, layout/menu do cliente, como as páginas chamam a API (axios/fetch,
   serviços, tipos), como o sistema identifica o cliente logado (de onde sai o clienteId), tema MUI,
   padrão de nomes de pastas e componentes, e se já existe biblioteca de testes (Vitest/Jest/RTL).
2. Leia ChatController.cs e os DTOs em ChatService.cs e confira como o enum PapelMensagem é serializado no
   JSON (número ou texto). O frontend deve seguir o que o backend realmente devolve.
3. Responda com: (a) o plano de arquivos que pretende criar/alterar; (b) COMO o clienteId é obtido hoje
   no frontend; se não houver login funcional para os clientes de demonstração (S001..S010, criados pelo seed
   sem senha), diga isso explicitamente e NÃO invente solução: apenas descreva as opções.
Pare aqui e espere minha aprovação.

ETAPA 2 (só depois de aprovada): IMPLEMENTE

API (rotas já existentes, prefixo api/clientes/{clienteId}/chat):
- POST mensagens           body { pergunta }          -> RespostaChatDto { mensagemId, texto, tipo, livros[] }
- GET  mensagens                                      -> MensagemChatDto[] { id, papel, texto, dataCriacao, livros[], util }
- POST mensagens/{id}/feedback  body { util: boolean } -> 204
- LivroChatDto { id, titulo, autor, categoria, numeroPaginas, precoVenda }
- Erros: 400 e 404 trazem { mensagem }. Falha do modelo NÃO é erro HTTP: vem como resposta normal com texto amigável.

Tela "Assistente de leitura":
1. Acesso pelo menu/área do cliente (somente perfil cliente).
2. Ao abrir, carrega o histórico (GET) e rola para a última mensagem.
3. Mensagens do cliente à direita, do assistente à esquerda.
4. Campo de pergunta com limite de 300 caracteres e contador; botão Enviar desabilitado se vazio, só espaços
   ou enviando; Enter envia.
5. Enquanto espera: indicador "Pensando..." (a resposta pode levar dezenas de segundos) e entrada bloqueada.
   Timeout do cliente HTTP de pelo menos 130 s para esta rota.
6. Resposta do assistente: texto + um card por livro em livros[] (título, autor, categoria, páginas, preço),
   com link para a página de detalhe do livro já existente no frontend.
7. Feedback: sob cada resposta do assistente, botões "Útil" e "Não útil". Ao clicar, chama o POST; o botão
   escolhido fica destacado e aparece "Obrigado pelo feedback". Permitir mudar a avaliação (reavaliar altera a
   existente). Carregar o estado inicial de util do histórico (null = sem avaliação).
8. Erros: 400 mostra a mensagem do backend; falha de rede mostra aviso e mantém a pergunta digitada; falha no
   feedback mostra aviso sem perder o estado anterior.
9. Estado vazio: mensagem de boas-vindas com 3 sugestões clicáveis que preenchem o campo
   ("Quero um livro de fantasia", "Quanto tem de páginas o livro que comprei por último?",
   "Qual livro você me recomenda hoje?").
10. Acessibilidade: aria-label nos botões, foco volta ao campo após enviar, área de mensagens com aria-live.

Atributos data-cy (para o Cypress do próximo passo), exatamente:
chat-pagina, chat-lista, chat-mensagem-cliente, chat-mensagem-assistente, chat-livro-card,
chat-input, chat-contador, chat-enviar, chat-carregando, chat-feedback-util, chat-feedback-nao-util,
chat-feedback-confirmacao, chat-erro, chat-sugestao.

Regras de qualidade:
- Tipos TypeScript espelhando os DTOs; nada de any.
- Chamadas à API no serviço/camada que o projeto já usa; componentes pequenos (lista, mensagem, card, entrada).
- Siga o padrão de pastas, nomes e tema do projeto. Comentários só onde não for óbvio.
- Se o projeto tiver testes de frontend, crie testes dos componentes de mensagem/feedback no mesmo padrão;
  se não tiver, não instale framework de teste, apenas me avise.

Ao terminar: rode o build e o lint do frontend, liste os arquivos criados/alterados, mostre as rotas do
React adicionadas e diga como abrir a tela. Se algo divergir do plano, pare e me mostre.
```
