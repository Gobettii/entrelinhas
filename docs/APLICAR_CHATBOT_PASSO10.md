# Passo 10: dataset v2 cumulativo (novas vendas + feedback aprovado + gêneros inexistentes)

Contrato v2.1, seções 8 e 9: o dataset é **cumulativo** (todos os exemplos da versão anterior + os novos), o treino
parte **sempre do modelo base**, e o manifesto registra o que entrou em cada versão (cenário 8 do professor).

Pré-requisito: Passo 9 aplicado, `--seed-feedback` e `--exportar-feedback C:\ia\feedback-v1` rodados, e o arquivo
`feedback-revisao.jsonl` revisado por você (`"aprovado": true` nas respostas boas, `revisor` preenchido).

Gêneros reservados para a **avaliação manual** (NÃO usar no treino): aventura, humor, economia, saúde.
É de propósito: o v1 errou "Quero um livro de aventura"; se a v2 acertar sem ter visto "aventura", é
generalização de verdade, e não memorização.

Cole o bloco na extensão. Primeiro **ler e propor**, sem alterar nada.

```
Contexto: Entrelinhas, RNF0044 (IA). Branch feature/chatbot-ia, sem push. Banco: entrelinhas_ia (variável
ConnectionStrings__DefaultConnection). Dataset v1 em C:\ia\dataset-v1 (hash 0e6514...658c) NÃO pode ser alterado.
Feedback revisado em C:\ia\feedback-v1\feedback-revisao.jsonl.

ETAPA 1: LEIA E PROPONHA (não altere nada ainda)
Leia GeradorDataset, BancoPerguntas, DatasetService, DatasetExportador, FeedbackExportador e o seeder de vendas
(ChatbotSeeder). Proponha o plano de arquivos, a CLI e as divergências com este documento. Responda:
(a) as linhas regeradas do v1 continuam idênticas quando só entram vendas novas? (a história do ponto k usa
    só as k primeiras compras, e o conjunto de candidatos não depende de compras posteriores?);
(b) como evitar que a pasta de saída do v2 sobrescreva a do v1.
Pare e espere minha aprovação.

ETAPA 2 (só depois de aprovada): IMPLEMENTE

A) Comando --seed-vendas-v2 (Development, idempotente)
   Cria 1 ou 2 compras NOVAS (pedido Entregue, data = agora) para cada cliente de S003 a S009, com livros
   ativos, com estoque, ainda não comprados por ele, escolhidos de forma determinística. NUNCA para S001 e S002.
   Segunda execução: 0 criados. Imprima "Seed de vendas v2: N pedidos para M clientes".
   (É o que demonstra "novas vendas entrando na nova versão".)

B) BancoPerguntas.GenerosInexistentes (banco ADICIONAL; o Padrao NÃO muda)
   Gêneros que não existem no catálogo, para respostas sem_resultados: biografia, história, poesia, infantil,
   culinária, esportes, viagens, filosofia, tecnologia, religião. Com 3 formulações por gênero.
   NÃO inclua: aventura, humor, economia, saúde (reservados à avaliação). Teste garantindo isso.
   A resposta é o tipo sem_resultados (livros [] e criterios {}), pelas mesmas regras e templates, e deve passar
   no RespostaValidator. Gerar em 1 ponto da linha do tempo por cliente de treino (o último), não em todos.

C) Comando --gerar-dataset <pasta> --versao v2 --anterior C:\ia\dataset-v1
                            --feedback C:\ia\feedback-v1\feedback-revisao.jsonl
   Gera treino.jsonl CUMULATIVO, nesta ordem e sem duplicatas (chave = hash SHA-256 da linha):
     1. TODAS as linhas de <anterior>\treino.jsonl, copiadas SEM alteração (herdados);
     2. exemplos novos de vendas (Gerar() regera tudo; entra o que ainda não estiver no passo 1);
     3. exemplos dos gêneros inexistentes (item B);
     4. exemplos de feedback com "aprovado": true.
   Regras do feedback aprovado: passa de novo no MascaradorDados (qualquer ocorrência exclui), tem a estrutura do
   exemplo (messages system/user/assistant, assistant = JSON com as 4 chaves), cliente não é de S001/S002, e não é
   duplicata. Linhas com aprovado false ou ausente NÃO entram e são contadas.
   avaliacao-apresentacao.jsonl: copiado SEM alteração do <anterior> (a comparação v1 x v2 usa o mesmo conjunto).
   Se a pasta de saída já existir com conteúdo, recusar com mensagem clara (não sobrescrever).
   Imprima: "Dataset v2: T exemplos (H herdados, N novos: V vendas, G gêneros, F feedback)".

D) Manifesto v2 (manifesto.json), com os campos do v1 mais:
   Versao ("v2"), Anterior { HashTreino, TotalTreino }, ExemplosHerdados, ExemplosNovos,
   NovosPorOrigem { Vendas, GenerosInexistentes, Feedback }, ComprasConsideradas (total atual) e
   ComprasNovas, Feedback { Revisados, Aprovados, NaoAprovados, ExcluidosNaSegundaCamada,
   Incluidos: [ids de FeedbackResposta] }, PorTipo e PorCliente (pseudônimos).
   Nunca nome, e-mail, CPF ou texto de pergunta no manifesto.

E) Testes xUnit (padrão do projeto):
   - v2 contém TODAS as linhas do v1, na ordem, sem alterá-las; HashTreino do v2 é estável (semente fixa).
   - Herdados + novos = total; contagens por origem batem com o manifesto.
   - Feedback com aprovado false não entra; aprovado true com dado pessoal é excluído de novo.
   - S001 e S002 não entram por vendas nem por feedback; avaliacao-apresentacao igual à do v1.
   - Gêneros do banco novo não incluem os reservados; todo exemplo dos gêneros passa no validador.
   - Pasta de saída existente é recusada.
   - Regressão: --gerar-dataset sem --versao continua gerando o v1 idêntico (hash 0e6514...658c).

F) Docs: COMANDOS_BANCO_IA.md (comandos novos, senha como <SUA_SENHA_LOCAL>) e .gitignore para a pasta do v2.

Ao terminar: dotnet test (esperado 182 mais os novos), dotnet build. NÃO rode os comandos no banco sem me
perguntar: mostre os comandos exatos. Commits separados, sem push. Se algo divergir do plano, pare e me mostre.
```

## Depois de rodar
Você terá em `C:\ia\dataset-v2`: `treino.jsonl`, `avaliacao-apresentacao.jsonl` e `manifesto.json`.
O notebook do Colab será ajustado para `VERSAO = "v2"` com os herdados lidos do manifesto.
