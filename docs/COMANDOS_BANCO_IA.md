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
