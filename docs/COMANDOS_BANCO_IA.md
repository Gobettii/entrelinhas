# Banco do chatbot: entrelinhas_ia

O chatbot (RNF0044) usa um banco separado, `entrelinhas_ia`, no mesmo PostgreSQL.
O banco `entrelinhas` (CRUD, vendas, análise, testes Cypress) não é usado nesses comandos.

A API lê a connection string da chave `ConnectionStrings:DefaultConnection`
(`appsettings.Development.json`). A variável de ambiente `ConnectionStrings__DefaultConnection`
tem prioridade sobre o arquivo e vale **só para a janela do PowerShell** onde foi definida.

Antes de rodar: a API precisa estar parada (o `dotnet run` recompila e a porta 5128 fica ocupada).

## Smart App Control

Nesta máquina o Smart App Control do Windows está ligado. Ele bloqueia o `Entrelinhas.Api.exe`, o "apphost" que o
`dotnet run` gera a cada compilação: o arquivo é novo, não tem assinatura nem reputação, e aparece o erro
"Uma política de Controle de Aplicativo bloqueou este arquivo". A DLL da API não é bloqueada, porque é carregada pelo
`dotnet.exe` (assinado); por isso o `dotnet build` e o `dotnet test` funcionam.

Solução, sem mexer em nenhuma configuração de segurança do Windows nem no `.csproj`: em toda janela do PowerShell,
antes de qualquer `dotnet run` (inclusive para subir a API na apresentação), defina

```powershell
$env:UseAppHost = "false"
```

O MSBuild lê variáveis de ambiente como propriedades: com isso o `.exe` não é gerado e o `dotnet run` inicia a API
pelo `dotnet.exe` com a DLL. Se precisar, as alternativas equivalentes são `dotnet run -p:UseAppHost=false` ou
`dotnet bin\Debug\net10.0\Entrelinhas.Api.dll <opções>`.

## Apontar para o entrelinhas_ia (PowerShell)

```powershell
cd C:\Users\mathe\OneDrive\Documentos\entrelinhas\backend\Entrelinhas.Api
$env:UseAppHost = "false"   # Smart App Control (ver acima)
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:ConnectionStrings__DefaultConnection = "Host=localhost;Port=5432;Database=entrelinhas_ia;Username=postgres;Password=<SUA_SENHA_LOCAL>"
```

## Criar o banco, popular e gerar o dataset

```powershell
# Cria o banco (se não existir) e aplica as migrations
dotnet ef database update --connection $env:ConnectionStrings__DefaultConnection

# Seed do chatbot: 46 livros, 10 clientes e 34 pedidos na 1ª vez; 0/0/0 nas seguintes
dotnet run -- --seed-chatbot

# Dataset de treino e avaliação (v1)
dotnet run -- --gerar-dataset C:\ia\dataset-v1
```

Um dataset nunca é sobrescrito: se a pasta de saída já existir com conteúdo, o comando recusa e não grava nada
(vale para o v1 e para o v2). O `C:\ia\dataset-v1` já existe, então gerar o v1 de novo exige outra pasta.

No `dotnet ef database update`, uma linha `fail: ... An error occurred using the connection to database 'entrelinhas_ia'`
na primeira execução é esperada: o EF tenta abrir o banco, vê que ele não existe e o cria.

## Feedback para o treino (Passo 9)

```powershell
# Histórico de chat de TESTE com avaliações (S003 a S010; nunca S001/S002), sem chamar o Ollama.
# Imprime "Seed de feedback: N mensagens, M avaliações (U úteis, X não úteis)"; 0 nas execuções seguintes.
dotnet run -- --seed-feedback

# Arquivos para a revisão humana: feedback-revisao.jsonl (só elegíveis, aprovado:false),
# feedback-nao-util.jsonl e feedback-resumo.json. Sem pasta, usa feedback-saida (ignorada pelo git).
dotnet run -- --exportar-feedback C:\ia\feedback-v1
```

Elegível = útil + `ResultadoValidacao` "ok" + sem dado pessoal (nem cru, nem a marca `[DADO REMOVIDO]`)
+ fora dos clientes da apresentação + `ContextoJson` e `SaidaBruta` presentes + sem prompt repetido.

A exportação grava também `feedback-revisao.csv` (UTF-8 com BOM, abre no Excel), com uma linha por elegível na mesma
ordem do jsonl: `feedbackId;origem;tipo;pergunta;resposta;aprovado;observacao`. `origem` é `sem-modelo` (dado de teste,
sem versão do modelo) ou o nome da versão que respondeu (ex.: `entrelinhas-rec:v1`); `resposta` é o texto que o cliente
viu. Na revisão humana, preencha `aprovado` com `sim` só nas respostas corretas, naturais e sem dado pessoal
(`nao` ou vazio = não aprovada) e, se quiser, a `observacao`. Depois:

```powershell
# Grava C:\ia\feedback-v1\feedback-revisado.jsonl (arquivo NOVO; o feedback-revisao.jsonl original não muda)
dotnet run -- --aplicar-revisao C:\ia\feedback-v1\feedback-revisao.csv --jsonl C:\ia\feedback-v1\feedback-revisao.jsonl --revisor "Matheus"
```

`sim` (sem diferença de maiúsculas ou acento) vira `"aprovado": true` e `"revisor"`; `nao` ou vazio viram `false`, com a
observação preservada. A planilha é recusada, sem gravar nada, se algum `aprovado` não for sim/nao/vazio, se um
`feedbackId` não existir no jsonl ou se aparecer repetido. Se o `feedback-revisado.jsonl` já existir, o comando recusa.
O dataset v2 usa o revisado: `--feedback C:\ia\feedback-v1\feedback-revisado.jsonl`.

## Dataset v2 cumulativo (Passo 10)

Só depois do seed e da exportação de feedback e da revisão humana do `feedback-revisao.jsonl`
(`"aprovado": true` e `revisor` preenchido nas respostas boas).

```powershell
# Novas vendas: 1 ou 2 pedidos ENTREGUE para S003 a S009 (nunca S001/S002; S010 segue sem compras), sem baixa
# de estoque. Imprime "Seed de vendas v2: N pedidos para M clientes"; 0 nas execuções seguintes.
dotnet run -- --seed-vendas-v2

# Treino cumulativo: todas as linhas do v1 sem alteração + regenerados do banco (vendas e perfil)
# + gêneros inexistentes + páginas difíceis + feedback aprovado. A avaliação é copiada do v1.
# --excluir-perguntas (opcional): feedback com pergunta da avaliação manual não entra (contado no manifesto).
dotnet run -- --gerar-dataset C:\ia\dataset-v2 --versao v2 --anterior C:\ia\dataset-v1 --feedback C:\ia\feedback-v1\feedback-revisado.jsonl --excluir-perguntas C:\ia\avaliacao-manual.csv
```

Páginas difíceis: pedidos por páginas (banco adicional, formulações novas) em que o livro preferido do cliente passa do
limite por até 15%; a resposta indica o melhor livro que cumpre o limite, mesmo fora da categoria preferida. Não entra
sem_resultados quando o catálogo ativo (com estoque) tem livro que atende o limite; esses descartes ficam no manifesto
em `DescartadosPaginasDificeis.SemResultadosFalso`.

Exploração do catálogo: pedidos para conhecer a loja ("Me mostra o catálogo de vocês.", banco adicional com 10
formulações), respondidos como recomendacao com os 3 primeiros livros pela pontuação do v1 e `criterios: {}`; 3 por
cliente de treino (cerca de 24 exemplos), na origem `NovosPorOrigem.ExploracaoCatalogo`.

Critérios não suportados: pedidos por um critério que o contrato não filtra (ano, preço, nota, editora, idioma ou
"sentimento", banco adicional com 14 formulações), respondidos como recomendacao de 1 a 3 livros pelas preferências,
com `criterios: {}` e um texto que diz que o filtro não existe, sem afirmar que os livros atendem ao pedido. 3 por
cliente de treino (cerca de 24 exemplos), na origem `NovosPorOrigem.CriteriosNaoSuportados`, depois da exploração.

Limitação declarada: a resposta sem_resultados por limite de páginas olha só os 8 candidatos do prompt; 13 exemplos
herdados do v1 têm esse defeito; melhoria futura: a seleção de candidatos considerar o limite de páginas pedido.

## Avaliação manual (perguntas que nunca entram no treino)

`C:\ia\avaliacao-manual.csv`, em UTF-8, separador `;`, cabeçalho `cliente;pergunta;tipo_esperado`, cliente S001 ou S002
e tipo_esperado entre recomendacao, duvida, livro_inexistente, sem_resultados, premissa_inviavel e fora_do_tema.

3 perguntas de exploração do catálogo foram acrescentadas ao conjunto manual DEPOIS de uma falha observada na sessão
de uso, como casos de regressão.

As 2 últimas perguntas do conjunto manual ("anos 90" e "mais barato") também foram acrescentadas DEPOIS de uma falha
observada (o modelo inventou chaves de critério fora do contrato, barradas pela R13), como casos de regressão.

Limitação declarada: pedidos por ano, preço, nota ou editora não são filtrados, porque esses dados não vão no prompt
(o contrato só filtra categoria, autor, máximo e mínimo de páginas). A resposta esperada é dizer que o filtro não
existe e sugerir livros pelas preferências do cliente.

```powershell
# Confere se alguma pergunta do CSV aparece nos datasets (IGUAL = texto normalizado igual;
# PARECIDA = sobreposição de palavras >= 0,8). Só lê arquivos, não usa o banco nem precisa da variável.
# Exit 0 = nenhuma IGUAL; 1 = há IGUAL; 2 = CSV ou pasta inválidos.
dotnet run -- --verificar-avaliacao C:\ia\avaliacao-manual.csv --datasets C:\ia\dataset-v1 C:\ia\dataset-v2
```

Limitação declarada: a verificação é por texto (igualdade normalizada e sobreposição de palavras). Ela não detecta
paráfrases de significado, como "Tem algo de aventura?" e "Quero uma história de aventuras"; essa revisão é humana.

## Avaliar modelos com o conjunto manual e comparar

Precisa do banco `entrelinhas_ia` (variável acima) e do Ollama com o modelo carregado. Não grava nada no banco:
usa o mesmo pipeline do chat (máscara, candidatos, prompt, Ollama, validação com nova tentativa), mas com o modelo
informado em `--modelo`, e não o da versão ativa.

```powershell
dotnet run -- --avaliar-manual C:\ia\avaliacao-manual.csv --modelo entrelinhas-rec:v1 --saida C:\ia\avaliacao
dotnet run -- --avaliar-manual C:\ia\avaliacao-manual.csv --modelo entrelinhas-rec:v2 --saida C:\ia\avaliacao

# Tabela Markdown (uma coluna por modelo + diferença entre a última e a primeira); grava comparacao.md
# na pasta do primeiro resumo. Só lê arquivos.
dotnet run -- --comparar C:\ia\avaliacao\resumo-entrelinhas-rec-v1.json C:\ia\avaliacao\resumo-entrelinhas-rec-v2.json
```

Saída de cada avaliação (o ":" do nome do modelo vira "-"): `avaliacao-<modelo>.csv`, com uma linha por pergunta, e
`resumo-<modelo>.json`, com as métricas gerais e por tipo esperado. Definições:
- **json_valido**: a última saída do modelo é um objeto JSON.
- **valido_1a_tentativa / valido_final**: passou em todas as regras (R1 a R14) na 1ª tentativa / na 1ª ou na nova.
- **tipo_obtido / tipo_correto**: o `tipo` da última saída parseável, comparado com o tipo esperado (mesmo que a
  resposta tenha sido barrada por outra regra).
- **motivo_falha**: a regra da última tentativa que falhou (ou "ollama: ..."); vazio se nenhuma falhou.
- **premissa_inviavel com livros vazio**: entre as perguntas com tipo esperado premissa_inviavel, a última saída
  parseável traz `livros: []`.
- **recomendacao_esperada_ok**: entre as perguntas com tipo esperado recomendacao, quantas terminaram em uma
  recomendação válida (valido_final e tipo_obtido = recomendacao). No resumo geral, no resumo por tipo e na comparação.
- **conferência do guardrail (100% por construção)**: as recomendações validadas satisfazem os critérios declarados.
  Dá sempre 100%, porque a regra R14 já barra a recomendação que não os satisfaz; só confirma que o guardrail
  funciona e fica no fim da tabela, fora do destaque.

O v2 confere o v1 antes de começar (SHA-256 do `treino.jsonl` igual ao `HashTreino` do manifesto e o mesmo número de
linhas) e usa a mesma semente e as mesmas repetições dele. A popularidade (vendidos) é congelada na data do v1, para
os pontos antigos se regenerarem idênticos; só a geração do dataset faz isso, o chat continua usando as vendas atuais.
Gêneros reservados à avaliação manual (aventura, humor, economia, saúde) não entram no treino.

Limitação declarada: a mensagem de teste tem `VersaoModeloId` nulo ("nenhum modelo gerou"), mas conversas reais
também ficam com nulo enquanto nenhuma versão do modelo estiver ativa. Os arquivos de feedback ficam fora do
repositório (`*.jsonl` e `feedback-saida/` no `.gitignore`).

## Subir a API usando o entrelinhas_ia

```powershell
dotnet run
```

## Chat: referência ao livro da resposta anterior

Cada pergunta é tratada de forma isolada, com uma exceção: se a pergunta não cita nenhum livro e contém "esse livro",
"este livro", "desse livro", "deste livro", "nesse livro", "neste livro", "esse título", "este título", "dele" ou "nele"
(como palavras inteiras), e a última resposta do assistente ao mesmo cliente indicou exatamente 1 livro, esse livro
entra no bloco "Livros citados na pergunta" do prompt. O texto da pergunta, o formato do prompt e o validador não mudam.
O `--avaliar-manual` não usa esse histórico: cada pergunta do CSV continua independente.

Pedido de variação: se a pergunta contém "outro", "outra", "outros", "outras", "diferente", "diferentes", "mais algum",
"mais alguma", "mais opções", "mais uma opção" ou "algo novo" (palavras inteiras), os livros das 2 últimas respostas do
assistente ao mesmo cliente saem dos candidatos recomendáveis daquela pergunta (a lista é completada pelos próximos).
Os livros citados na pergunta não são afetados; se a exclusão deixaria zero candidatos, ela é ignorada. O
`--avaliar-manual` também não usa esse histórico.

## Limpar o chat dos clientes da apresentação (S001 e S002)

```powershell
# Simulação: só mostra quantas mensagens de chat, avaliações e preferências de origem Conversa existem
dotnet run -- --limpar-chat-apresentacao

# Apaga de verdade (em uma transação)
dotnet run -- --limpar-chat-apresentacao --confirmar
```

Apaga só, de S001 e S002: as avaliações (FeedbacksResposta), as mensagens do chat (MensagensChat) e as preferências
com origem Conversa. Nunca toca em outros clientes, nas preferências de origem Perfil, em pedidos, livros ou versões
do modelo. Serve para começar a apresentação com o chat desses dois clientes vazio.

## Telas de admin

O admin não é criado por seed nem por migration: é uma linha de `Clientes` com o e-mail `admin@entrelinhas.com`
(o frontend reconhece o admin pelo e-mail). O seed do chatbot só cria S001 a S010, então um entrelinhas_ia novo não
tem admin. Desde 24/11/2026 ele foi copiado do banco normal (Id 11 no entrelinhas_ia, `Codigo` vazio, sem endereços
nem cartões). Como o código é vazio, o admin não entra no dataset (só clientes com código "S..."), no export de
feedback nem na avaliação manual, e o widget de chat fica oculto para ele.

No entrelinhas_ia o admin vê 45 pedidos, todos ENTREGUE (nada para despachar/entregar), e trocas e cupons vazios.
Para demonstrar o fluxo completo de admin, use o banco normal: remova a variável ConnectionStrings__DefaultConnection
e reinicie a API.

### Copiar o admin do banco normal para o entrelinhas_ia (idempotente)

Não precisa recompilar nem reiniciar a API; depois, recarregue a tela "Quem está usando o sistema?". A senha do
admin passa só pelo pipe entre os dois `psql` (não fica em arquivo, comando ou saída). Rodar de novo insere 0 linhas
(`WHERE NOT EXISTS` pelo e-mail). Um INSERT direto não passa pelo `SaveChangesAsync`, então não gera `LogsOperacao`.

Backup antes (fora do git):

```bash
export PGPASSWORD='<SUA_SENHA_LOCAL>'
P="/c/Program Files/PostgreSQL/18/bin"
"$P/pg_dump" -h localhost -U postgres -d entrelinhas_ia --no-owner -f C:/ia/backup-entrelinhas_ia-AAAAMMDD.sql
```

`admin-origem.sql`:

```sql
\copy (SELECT "Nome","Email","Cpf","Genero","DataNascimento","Ranking","Ativo","TelefoneTipo","TelefoneDdd","TelefoneNumero","SenhaHash","Codigo" FROM "Clientes" WHERE "Email" = 'admin@entrelinhas.com') TO STDOUT
```

`admin-destino.sql`:

```sql
\set ON_ERROR_STOP on
BEGIN;
CREATE TEMP TABLE admin_origem ON COMMIT DROP AS
  SELECT "Nome","Email","Cpf","Genero","DataNascimento","Ranking","Ativo","TelefoneTipo","TelefoneDdd","TelefoneNumero","SenhaHash","Codigo"
  FROM "Clientes" WITH NO DATA;
\copy admin_origem FROM pstdin
INSERT INTO "Clientes" ("Nome","Email","Cpf","Genero","DataNascimento","Ranking","Ativo","TelefoneTipo","TelefoneDdd","TelefoneNumero","SenhaHash","Codigo")
SELECT "Nome","Email","Cpf","Genero","DataNascimento","Ranking","Ativo","TelefoneTipo","TelefoneDdd","TelefoneNumero","SenhaHash","Codigo"
FROM admin_origem o
WHERE o."Email" = 'admin@entrelinhas.com'
  AND NOT EXISTS (SELECT 1 FROM "Clientes" c WHERE c."Email" = 'admin@entrelinhas.com');
COMMIT;
```

Executar (Git Bash; esperado `INSERT 0 1` na primeira vez e `INSERT 0 0` nas seguintes):

```bash
"$P/psql" -X -q -h localhost -U postgres -d entrelinhas -f admin-origem.sql \
  | "$P/psql" -X -h localhost -U postgres -d entrelinhas_ia -f admin-destino.sql
```

Para desfazer, restaure o backup ou apague só o admin:
`DELETE FROM "Clientes" WHERE "Email" = 'admin@entrelinhas.com' AND "Codigo" = '';` (no entrelinhas_ia).

## Voltar ao banco normal (na mesma janela)

```powershell
Remove-Item Env:ConnectionStrings__DefaultConnection
```
