# Banco do chatbot: entrelinhas_ia

O chatbot (RNF0044) usa um banco separado, `entrelinhas_ia`, no mesmo PostgreSQL.
O banco `entrelinhas` (CRUD, vendas, análise, testes Cypress) não é usado nesses comandos.

A API lê a connection string da chave `ConnectionStrings:DefaultConnection`
(`appsettings.Development.json`). A variável de ambiente `ConnectionStrings__DefaultConnection`
tem prioridade sobre o arquivo e vale **só para a janela do PowerShell** onde foi definida.

Antes de rodar: a API precisa estar parada (o `dotnet run` recompila e a porta 5128 fica ocupada).

## Apontar para o entrelinhas_ia (PowerShell)

```powershell
cd C:\Users\mathe\OneDrive\Documentos\entrelinhas\backend\Entrelinhas.Api
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:ConnectionStrings__DefaultConnection = "Host=localhost;Port=5432;Database=entrelinhas_ia;Username=postgres;Password=<SUA_SENHA_LOCAL>"
```

## Criar o banco, popular e gerar o dataset

```powershell
# Cria o banco (se não existir) e aplica as migrations
dotnet ef database update --connection $env:ConnectionStrings__DefaultConnection

# Seed do chatbot: 46 livros, 10 clientes e 34 pedidos na 1ª vez; 0/0/0 nas seguintes
dotnet run -- --seed-chatbot

# Dataset de treino e avaliação
dotnet run -- --gerar-dataset C:\ia\dataset-v1
```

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
Depois da exportação, a revisão humana troca `"aprovado": false` por `true` só nas respostas corretas.

Limitação declarada: a mensagem de teste tem `VersaoModeloId` nulo ("nenhum modelo gerou"), mas conversas reais
também ficam com nulo enquanto nenhuma versão do modelo estiver ativa. Os arquivos de feedback ficam fora do
repositório (`*.jsonl` e `feedback-saida/` no `.gitignore`).

## Subir a API usando o entrelinhas_ia

```powershell
dotnet run
```

## Telas de admin

No entrelinhas_ia não existe admin. Para mostrar telas de admin, remova a variável ConnectionStrings__DefaultConnection e reinicie a API.

## Voltar ao banco normal (na mesma janela)

```powershell
Remove-Item Env:ConnectionStrings__DefaultConnection
```
