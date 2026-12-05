# Entrelinhas

E-commerce de livros feito para a disciplina de Laboratório de Engenharia de Software (Fatec).
Front-end em React + TypeScript com Vite, API em ASP.NET Core (.NET 10) com Entity Framework Core e PostgreSQL,
e um chatbot de recomendação de livros que roda localmente com o Ollama.

## Pré-requisitos

| Ferramenta | Versão | Observação |
|---|---|---|
| .NET SDK | 10 (`net10.0`); testado com 10.0.400 | O repositório não tem `global.json` |
| Ferramenta `dotnet-ef` | 10.0.11 | Só para o caminho A do banco: `dotnet tool install --global dotnet-ef --version 10.0.11` |
| Node.js | Testado com 24.19.0 e npm 11.17.0 | O `package.json` não fixa versão (`engines`) |
| PostgreSQL | Testado com 18.6 | Servidor e `psql` |
| Ollama | Testado com 0.40.21 | Só para o chat. Modelo configurado em `Ollama:Modelo`: `entrelinhas-rec-v0` |
| Cypress | 16.1.0 | Instalado pelo `npm ci`, em `frontend` |
| xUnit | 2.9.3 | Restaurado pelo `dotnet test` |

Principais pacotes: React 19.2, Vite 8.2, MUI 9.3, Recharts 3.10, axios 1.21,
EF Core 10.0.11 e Npgsql.EntityFrameworkCore.PostgreSQL 10.0.3.

## Configuração

A API lê a connection string da chave `ConnectionStrings:DefaultConnection`. **Nunca grave senha em arquivo versionado.**
Use uma destas formas:

```powershell
# Opção 1: User Secrets (fica fora do repositório), dentro de backend/Entrelinhas.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=<banco>;Username=<usuario>;Password=<senha>"

# Opção 2: variável de ambiente, válida só na janela atual do PowerShell (tem prioridade sobre o User Secrets)
$env:ConnectionStrings__DefaultConnection = "Host=localhost;Port=5432;Database=<banco>;Username=<usuario>;Password=<senha>"
```

Outras chaves, em `backend/Entrelinhas.Api/appsettings.json`:

| Chave | Padrão | Para quê |
|---|---|---|
| `Carrinho:TempoBloqueioMinutos` | 30 (5 em `appsettings.Development.json`) | Prazo de reserva dos itens no carrinho |
| `Carrinho:AvisoAntesMinutos` | 5 (2 em Development) | Aviso antes de o prazo expirar |
| `Ollama:BaseUrl` | `http://localhost:11434` | Endereço do Ollama |
| `Ollama:Modelo` | `entrelinhas-rec-v0` | Modelo usado quando não há versão ativa na tabela `VersoesModelo` |
| `Ollama:TimeoutSegundos` | 120 | Tempo máximo de espera por resposta do modelo |

O front-end chama a API em `http://localhost:5128/api`, um endereço fixo no código
(`frontend/src/services/api.ts`). O CORS da API libera só `http://localhost:5173`.

## Banco de dados

Escolha **um** dos dois caminhos e não misture os dois.
O `02_carga.sql` não inclui `__EFMigrationsHistory`: um banco criado pelo caminho B não tem histórico de migrations,
e um `dotnet ef database update` posterior tentaria recriar as tabelas.

Comece criando um banco vazio:

```powershell
psql -U <usuario> -d postgres -c "CREATE DATABASE <banco>"
```

**Caminho A: migrations + carga**

```powershell
cd backend/Entrelinhas.Api
dotnet ef database update          # usa a connection string configurada acima
cd ../..
psql -v ON_ERROR_STOP=1 -U <usuario> -d <banco> -f database/02_carga.sql
```

**Caminho B: scripts SQL**

```powershell
psql -v ON_ERROR_STOP=1 -U <usuario> -d <banco> -f database/01_criacao.sql
psql -v ON_ERROR_STOP=1 -U <usuario> -d <banco> -f database/02_carga.sql
```

`01_criacao.sql` é a estrutura gerada a partir das 8 migrations. `02_carga.sql` traz os dados de demonstração (seção abaixo),
incluindo as bandeiras de cartão (Visa, Mastercard e Elo) e os grupos de precificação.

## Como subir

Na ordem:

1. **API**, porta 5128, ambiente Development:
   ```powershell
   cd backend/Entrelinhas.Api
   dotnet run --launch-profile http
   ```
   Para conferir: `http://localhost:5128/api/livros`.
2. **Front-end**, porta 5173:
   ```powershell
   cd frontend
   npm ci
   npm run dev
   ```
   Abra `http://localhost:5173`.
3. **Ollama**, só para o chat: deixe o serviço do Ollama rodando em `http://localhost:11434` com o modelo configurado em
   `Ollama:Modelo`. Confira com `ollama list`. **O modelo não está no repositório**: os arquivos do modelo (`*.gguf`) são
   ignorados pelo git. Sem o Ollama, o resto do sistema funciona, e o chat responde que o assistente está indisponível.

## Testes

```powershell
# xUnit: não precisa de banco nem da API
cd backend
dotnet test

# Cypress: precisa da API (5128) e do front-end (5173) no ar
cd frontend
npx cypress run                 # todos os testes, sem interface
npx cypress open                # interface do Cypress
npx cypress run --spec "cypress/e2e/pedido.cy.ts"
```

- Os testes Cypress **gravam dados** no banco para o qual a API aponta. Use um banco de desenvolvimento, nunca o da demonstração.
- Os testes de análise (`analise-vendas.cy.ts`) e de carrinho (`carrinho-bloqueio.cy.ts`) usam endpoints que só existem
  com a API em **Development** (`POST /api/dev/seed-analise` e `POST /api/carrinho/{id}/simular-expiracao`).
- `chat-widget.cy.ts` exige o Ollama no ar e a API apontando para um banco com os dados do seed do chatbot (cliente S010).
- No terminal integrado do VS Code, o Cypress pode encerrar sem log por causa da variável `ELECTRON_RUN_AS_NODE`.
  Nesse caso, rode antes `Remove-Item Env:ELECTRON_RUN_AS_NODE` ou use outro terminal.

## Dados de demonstração

Carregados pelo `database/02_carga.sql`. **Todos os dados são fictícios**, inclusive o cartão e a senha abaixo.

| Cliente | Para quê | Detalhes |
|---|---|---|
| `seed.analise@entrelinhas.com` | Compra e cupons | 2 endereços e 1 cartão; cupons `PROMO15` (promocional, R$ 15,00) e `TROCA40` (troca, R$ 40,00); 47 pedidos usados pela análise de vendas |
| `admin@entrelinhas.com` | Administrador | 2 endereços e 1 cartão; o front-end trata este e-mail como administrador |
| S001 a S010 (`s001@seed.entrelinhas.test` …) | Chat e análise | Preferências e compras para o chat; **sem endereço nem cartão**, então não finalizam compra |

- Cartão de teste: `4111111111111111`. Cartões terminados em `0000` são recusados pela operadora simulada.
- Senha de exemplo do administrador: `Senha@123`. A tela de entrada não pede senha: basta escolher o usuário.

## Estrutura de pastas

```text
entrelinhas/
├── Bandeiras-Visa.sql           bandeiras de cartão (já incluídas no 02_carga.sql)
├── database/
│   ├── 01_criacao.sql           estrutura do banco
│   └── 02_carga.sql             dados de demonstração
├── backend/
│   ├── Entrelinhas.sln
│   ├── Entrelinhas.Api/         Controllers, Services (e Services/Chatbot), DTOs, Models, Data, Migrations
│   └── Entrelinhas.Tests/       testes xUnit
└── frontend/
    ├── src/                     pages, components, contexts, hooks, services, types
    └── cypress/                 e2e (testes Cypress), support, fixtures
```

## Limitações conhecidas

- A senha do cliente é gravada sem criptografia (RNF0033 não atendido).
- Não há login nem autenticação. O administrador é definido no front-end pelo e-mail fixo `admin@entrelinhas.com`, e só a
  análise de vendas confere na API o cabeçalho `X-Perfil: admin`, que não é segurança real.
- Endereços não podem ser editados nem excluídos; só adicionados.
- A exportação dos dados do gráfico para planilha (RF0058) não foi implementada.
- O modelo de linguagem do chat não está no repositório e precisa existir no Ollama local.
