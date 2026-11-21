# Passo 9: feedback para o treino (dados de teste, exportação, filtro e revisão)

Contrato v2.1, seções 6, 7, 8 (item 10) e 9. Regras do contrato:
- Resposta **útil** vira exemplo de treino somente se (a) passou na validação, (b) passou na proteção de dados
  e (c) passou na **revisão humana**.
- Resposta **não útil** fica fora do treino e registrada para análise.
- Clientes da apresentação (S001 e S002) **nunca** entram no treino, nem pelo feedback.

Este passo NÃO gera o dataset v2 (isso é o Passo 10). Ele cria os dados e o arquivo de revisão.

Cole o bloco abaixo na extensão. Primeiro **ler e propor**, sem alterar nada.

```
Contexto: Entrelinhas, RNF0044 (IA). Branch feature/chatbot-ia, sem push. Banco de trabalho do chatbot:
entrelinhas_ia (use a variável ConnectionStrings__DefaultConnection como em docs/COMANDOS_BANCO_IA.md).
Já existem: MensagensChat (Texto, TipoResposta, LivroIds, ContextoJson, SaidaBruta, VersaoModeloId,
ResultadoValidacao, Tentativas), FeedbacksResposta (MensagemChatId único, Util), MascaradorDados,
RespostaValidator, GeradorDataset, ChatbotSeeder, DatasetExportador (Pseudonimo) e a CLI
--seed-chatbot / --gerar-dataset (só em Development).

ETAPA 1: LEIA E PROPONHA (não altere nada ainda)
1. Leia ChatService (como grava ContextoJson e SaidaBruta: formato exato, se ContextoJson contém as mensagens
   system+user enviadas ao modelo), GeradorDataset (o que dá para reaproveitar: templates, pontuação,
   montagem dos exemplos) e DatasetExportador/DatasetService.
2. Diga se dá para reconstruir o ContextoPrompt a partir do ContextoJson para REVALIDAR uma resposta com o
   RespostaValidator. Se não der, proponha usar o ResultadoValidacao == "ok" gravado na hora.
3. Proponha o plano de arquivos, os comandos de CLI e as divergências com este documento.
Pare e espere minha aprovação.

ETAPA 2 (só depois de aprovada): IMPLEMENTE

A) Comando --seed-feedback (Development, idempotente, usa o banco apontado pela variável)
   Cria um histórico de chat de teste, SEM chamar o Ollama:
   - Clientes: S003 a S010. NUNCA S001 nem S002 (ChatbotSeedDados.ClientesDaApresentacao).
   - Perguntas de um banco NOVO de formulações (diferente das usadas no GeradorDataset, para trazer variedade
     de linguagem), cerca de 8 a 10 por cliente, cobrindo os 6 tipos de resposta.
   - A resposta de cada pergunta é construída pelas mesmas regras e templates do GeradorDataset, passa pelo
     RespostaValidator e é gravada exatamente como o ChatService grava: duas linhas em MensagensChat
     (cliente e assistente), com ContextoJson (prompt exato), SaidaBruta, TipoResposta, LivroIds,
     ResultadoValidacao = "ok", Tentativas = 1 e VersaoModeloId = NULL (nenhum modelo gerou: é o marcador
     de dado de teste).
   - Datas espalhadas nos últimos 14 dias, em ordem coerente (pergunta antes da resposta).
   - Feedback: cerca de 70% útil e 30% não útil, determinístico (semente fixa). Inclua de propósito:
       * 2 perguntas úteis que contêm e-mail ou telefone (para provar que o filtro de dados as exclui);
       * 2 respostas úteis do tipo premissa_inviavel e 2 de livro_inexistente;
       * 1 pergunta útil duplicada em outro cliente (para provar a deduplicação).
   - Segunda execução: 0 criados. Imprima "Seed de feedback: N mensagens, M avaliações (U úteis, X não úteis)".

B) Comando --exportar-feedback <pasta> (Development)
   Lê MensagensChat do assistente com FeedbackResposta e gera:
   - feedback-revisao.jsonl: um exemplo por linha, SOMENTE elegíveis (útil + ResultadoValidacao "ok"
     + sem dado pessoal na pergunta nem na resposta, conforme MascaradorDados, qualquer ocorrência exclui
     + cliente fora da apresentação + ContextoJson e SaidaBruta presentes + sem duplicata do mesmo prompt).
     Formato de cada linha: { feedbackId, mensagemId, clientePseudonimo (mesma função Pseudonimo do dataset),
     versaoModelo (nome ou "sem-modelo"), tipo, pergunta, resposta, messages:[system,user,assistant]
     (assistant = SaidaBruta exata), aprovado:false, revisor:"", observacao:"" }.
   - feedback-nao-util.jsonl: as não úteis (sem entrar no treino), com os mesmos campos descritivos.
   - feedback-resumo.json: total de avaliações, úteis, não úteis, elegíveis e as exclusões por motivo
     (validação, dado pessoal, cliente da apresentação, sem contexto, duplicata).
   Imprima o resumo. NÃO grave perguntas ou respostas fora da pasta pedida, e a pasta nunca vai para o git.

C) Testes xUnit (InMemory, padrão do projeto):
   - Seed: não cria para S001/S002; idempotente; toda resposta semeada passa no validador; ~70/30;
     VersaoModeloId nulo.
   - Exportação: elegível entra; não útil vai para o outro arquivo; e-mail/telefone excluídos; duplicata
     excluída; cliente da apresentação excluído; resumo bate com os arquivos.

D) Atualize docs/COMANDOS_BANCO_IA.md com os dois comandos (senha como <SUA_SENHA_LOCAL>) e acrescente ao
   .gitignore a pasta de saída do feedback, se ainda não estiver coberta.

Ao terminar: dotnet test (esperado 154 mais os novos), dotnet build. NÃO rode o seed nem a exportação no
entrelinhas_ia sem me perguntar: mostre os comandos exatos. Commit: "(i) Chatbot (RNF0044): seed e exportação
de feedback", e outro para docs. Sem push. Se algo divergir do plano, pare e me mostre.
```

## Revisão humana (depois de rodar os comandos)

1. Abra `feedback-revisao.jsonl` e leia cada linha.
2. Troque `"aprovado": false` por `true` **só** nas respostas corretas, naturais e sem dado pessoal
   (nomes próprios não são detectados de forma confiável por regras, por isso a leitura é obrigatória).
3. Preencha `revisor` e, se quiser, `observacao`.
4. Guarde o arquivo: ele é a entrada do Passo 10.
