# Passo 8: preferências do cliente (critério e do enunciado)

Decisão documentada: as preferências vêm de **Perfil + conversa**.
- **Perfil:** o cliente marca categorias e autores na tela de perfil (origem `Perfil`).
- **Conversa:** quando o assistente faz uma recomendação baseada em categoria ou autor, o chat oferece o botão
  "Salvar como preferência". O cliente confirma e a preferência é gravada com origem `Conversa`.
  Nada é deduzido sozinho: só entra no prompt e no treino o que o cliente confirmou.

Cole o bloco abaixo na extensão. Ela deve primeiro **ler e propor**, sem alterar nada.

```
Contexto: Entrelinhas, RNF0044 (IA), chatbot de recomendação. A tabela PreferenciasCliente e a entidade
PreferenciaCliente (Tipo: Categoria|Autor, Valor, Origem: Perfil|Conversa, índice único ClienteId+Tipo+Valor)
já existem e o seed já grava preferências. Falta o endpoint, a regra, a tela de perfil e o botão no chat.
Branch: continue em feature/chatbot-ia, com commits próprios para este passo. Sem push.

ETAPA 1: LEIA E PROPONHA (não altere nada ainda)
1. Backend: leia como CandidatosService/PromptBuilder lêem as preferências (formato "Preferências: ...",
   categorias primeiro e depois "autor: X"), se há limite de quantidade, e como ChatService devolve a resposta.
   Confira se os critérios validados (criterios.categoria / criterios.autor) estão acessíveis em ChatService
   depois da validação.
2. Frontend: leia a página de Perfil do cliente, como ela é organizada e como as outras seções salvam dados.
3. Proponha o plano de arquivos, as rotas (siga o padrão real do projeto, como api/chat/{clienteId}),
   e a lista de data-testid. Aponte divergências com este documento. Pare e espere minha aprovação.

ETAPA 2 (só depois de aprovada): IMPLEMENTE

Backend (Controller -> Service -> DbContext):
1. PreferenciaService + PreferenciaController:
   - GET    lista as preferências do cliente: [{ id, tipo, valor, origem }] (categorias primeiro, depois autores).
   - POST   adiciona { tipo, valor, origem }. Regras:
       a) cliente existe e está ativo; senão 404.
       b) tipo é Categoria ou Autor; valor é aparado e não vazio.
       c) o valor deve existir no catálogo (categoria de algum livro, ou autor de algum livro), comparando sem
          acento, sem diferença de maiúscula e sem pontuação (use o TextoNormalizador existente). Grave o valor
          CANÔNICO, como está no catálogo. Valor desconhecido: 400 com mensagem em texto, por exemplo
          "Categoria não encontrada no catálogo.".
       d) limite de 5 categorias e 5 autores por cliente: acima disso, 400 com mensagem clara.
       e) se já existe (mesmo tipo e valor canônico), é idempotente: devolve a existente, sem duplicar e sem
          trocar a origem original.
   - DELETE remove uma preferência do próprio cliente; de outro cliente ou inexistente: 404.
   - GET de opções para a tela: categorias e autores distintos do catálogo de livros ATIVOS, ordenados.
2. Sugestão de preferência no chat:
   - RespostaChatDto ganha "sugestoesPreferencia": [{ tipo, valor }] (lista vazia por padrão).
   - Só quando tipo == recomendacao e a resposta VALIDADA trouxe criterios.categoria e/ou criterios.autor.
   - Exclui o que o cliente já tem salvo. Valor canônico do catálogo. Máximo 2 sugestões.
   - Não persiste nada: só sugere. Quem grava é o POST de preferências, quando o cliente confirma.
   - Mensagens antigas (histórico) não precisam trazer a sugestão.
3. Não mude PromptBuilder, validador nem dataset.

Frontend:
1. Perfil: seção "Minhas preferências de leitura". Categorias como chips alternáveis (marcado = salvo, salva
   ao clicar, com aviso de sucesso/erro). Autores com campo de busca/autocomplete a partir das opções do
   catálogo; adicionar e remover por chip. Mostrar contagem (ex.: 2/5) e mensagem quando atingir o limite.
2. Chat: sob a resposta com sugestoesPreferencia, botão "Salvar [valor] como preferência" (um por sugestão).
   Ao confirmar: chama o POST com origem Conversa, o botão some e aparece "Preferência salva". Erros ficam
   visíveis sem perder o chat.
3. Siga os padrões do projeto (services/, types/, data-testid, MUI). Sem any.

data-testid (ajuste só se conflitar com a convenção do projeto e me entregue a lista final):
   preferencias-secao, preferencia-categoria-chip, preferencia-autor-input, preferencia-autor-adicionar,
   preferencia-autor-chip, preferencia-remover, preferencia-contagem, preferencia-erro,
   chat-salvar-preferencia, chat-preferencia-confirmacao.

Testes xUnit (padrão do projeto, InMemory):
   - POST: categoria válida, autor válido, valor inexistente (400), valor com acento/caixa diferente grava o
     canônico, duplicado idempotente sem trocar origem, limite de 5 categorias e de 5 autores, cliente inativo/
     inexistente (404).
   - DELETE: do próprio cliente, de outro cliente (404), inexistente (404).
   - Opções: só livros ativos, sem repetição, ordenadas.
   - ChatService: recomendação com criterios.categoria gera sugestão; já salva não sugere; tipo diferente de
     recomendacao não sugere; máximo 2.

Ao terminar: rode dotnet test (informe o total, esperado 120 mais os novos), dotnet build, vite build e lint.
Liste arquivos, rotas, DTOs novos e a lista final de data-testid. Commits separados:
(g) backend de preferências, (h) frontend de preferências. Mostre git log --oneline.
Se algo divergir do plano, pare e me mostre.
```
