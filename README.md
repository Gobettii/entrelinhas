# Entrelinhas

E-commerce de livros desenvolvido como projeto acadêmico da disciplina **Laboratório de Engenharia de Software (LES)**, na Fatec. O sistema cobre o ciclo completo da venda, do cadastro do cliente à troca, mais a análise gerencial de vendas e um chat de recomendação de livros, seguindo o documento de requisitos (DRS) da disciplina.

> Projeto acadêmico: não há autenticação real, e o pagamento é simulado. Veja [Decisões de projeto](#decisões-de-projeto).

## Funcionalidades

**Cliente**
- Cadastro com endereços de cobrança e entrega e cartões de crédito (um preferencial), consulta com filtros, alteração, inativação e reativação
- Catálogo de livros e carrinho, com validação de estoque
- Compra: frete por região do CEP, endereço cadastrado ou novo, pagamento com um ou mais cartões e cupons
- Consulta de pedidos, solicitação de troca, notificações e cupons de troca
- Chat de recomendação de livros, com um modelo de linguagem rodando localmente no Ollama

**Administrador**
- Cadastro de livros e entrada em estoque (valor de venda calculado pelo grupo de precificação)
- Aprovação de pedidos, despacho (EM TRANSPORTE) e confirmação de entrega (ENTREGUE)
- Autorização de trocas, confirmação de recebimento, geração de cupom e reentrada em estoque
- Análise de vendas: gráfico de linhas por categoria e por mês, para um período escolhido

**Sistema**
- Ciclo de status do pedido: EM PROCESSAMENTO → APROVADA ou REPROVADA → EM TRANSPORTE → ENTREGUE → EM TROCA → TROCA AUTORIZADA → TROCADO
- Bloqueio temporário de estoque no carrinho, com prazo parametrizável
- Cupom de troca gerado quando os cupons superam o valor da compra e no recebimento de itens trocados
- Log de operações de escrita (data, hora, usuário e dados alterados)

## Tecnologias e versões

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

Arquitetura do backend: `Controller → Service → DbContext`, com DTOs de entrada e saída. Regras de negócio violadas lançam `ValidacaoException` e a API responde HTTP 400 com a mensagem.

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
incluindo as bandeiras de cartão (Visa, Mastercard e Elo, RN0025) e os grupos de precificação.

## Como executar

Na ordem:

1. **API**, porta 5128, ambiente Development:
   ```powershell
   cd backend/Entrelinhas.Api
   dotnet run --launch-profile http
   ```
   Para conferir: `http://localhost:5128/api/livros`. A API não recarrega sozinha: após alterar o código, pare e rode de novo.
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

### Perfis de uso
Não há login. O perfil **administrador** é a sessão iniciada com o e-mail `admin@entrelinhas.com`; qualquer outro cliente cadastrado usa o perfil de cliente.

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

Arquivos em `frontend/cypress/e2e/`:

| Arquivo | Cobre |
|---|---|
| `cadastro-cliente.cy.ts`, `validacoes-cliente.cy.ts` | Cadastro de cliente e regras RN0021, RN0022, RN0025, RF0027, unicidade de CPF e e-mail |
| `gerenciamento-cliente.cy.ts`, `perfil-cliente.cy.ts` | Alteração, consulta, inativação e perfil (RF0022 a RF0026) |
| `pedido.cy.ts` | Carrinho, endereço, frete, pagamento e regras de cupom (RN0031, RN0033 a RN0036) |
| `venda-completa.cy.ts`, `compra-multiplos-pagamentos.cy.ts`, `compra-cupom-gerado.cy.ts` | Finalização da compra, vários meios de pagamento e cupom de troca gerado em uma compra e usado em outra |
| `admin-pedidos.cy.ts` | Despacho e entrega de pedidos pelo administrador |
| `troca.cy.ts` | Solicitação de troca, autorização, notificação, cupom e reentrada em estoque |
| `carrinho-bloqueio.cy.ts` | Bloqueio temporário dos itens do carrinho e revalidação do estoque |
| `analise-vendas.cy.ts` | Análise de vendas por categoria (RF0055, RNF0043, RNF0011) |
| `chat-widget.cy.ts` | Widget do assistente de leitura |

- Os testes Cypress **gravam dados** no banco para o qual a API aponta. Use um banco de desenvolvimento, nunca o da demonstração.
- Os testes de análise (`analise-vendas.cy.ts`) e de carrinho (`carrinho-bloqueio.cy.ts`) usam endpoints que só existem
  com a API em **Development** (`POST /api/dev/seed-analise` e `POST /api/carrinho/{id}/simular-expiracao`).
- `chat-widget.cy.ts` exige o Ollama no ar e a API apontando para um banco com os dados do seed do chatbot (cliente S010).
- No terminal integrado do VS Code, o Cypress pode encerrar sem log por causa da variável `ELECTRON_RUN_AS_NODE`.
  Nesse caso, rode antes `Remove-Item Env:ELECTRON_RUN_AS_NODE` ou use outro terminal.

Convenções: elementos por `data-testid`, dados de apoio criados por `cy.request` na API, nomes únicos por execução e testes independentes entre si.

## Dados de demonstração

Carregados pelo `database/02_carga.sql`. **Todos os dados são fictícios**, inclusive o cartão e a senha abaixo.

| Cliente | Para quê | Detalhes |
|---|---|---|
| `seed.analise@entrelinhas.com` | Compra e cupons | 2 endereços e 1 cartão; cupons `PROMO15` (promocional, R$ 15,00) e `TROCA40` (troca, R$ 40,00); 47 pedidos usados pela análise de vendas |
| `admin@entrelinhas.com` | Administrador | 2 endereços e 1 cartão; o front-end trata este e-mail como administrador |
| S001 a S010 (`s001@seed.entrelinhas.test` …) | Chat e análise | Preferências e compras para o chat; **sem endereço nem cartão**, então não finalizam compra |

- Cartão de teste: `4111111111111111`. Cartões terminados em `0000` são recusados pela operadora simulada.
- Senha de exemplo do administrador: `Senha@123`. A tela de entrada não pede senha: basta escolher o usuário.

## Estrutura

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

## Requisitos e rastreabilidade

Cada funcionalidade e cada teste referencia o ID do requisito no DRS, por exemplo RF0031 (carrinho), RN0036 (cupom de troca) e RNF0043 (gráfico de linhas). O DRS não está versionado neste repositório.

## Decisões de projeto

- **Frete (RF0034):** tarifa por região (1º dígito do CEP) mais R$ 2,00 por unidade.
- **Pagamento (RN0037):** a operadora de cartão é simulada por uma classe do sistema, como o DRS permite. Em produção seria substituída por um gateway de pagamento.
- **Sem autenticação:** o perfil administrador é identificado pela sessão da tela e por um cabeçalho (`X-Perfil: admin`) nos endpoints de análise. Isso atende ao critério acadêmico, mas não é segurança real.
- **Análise de vendas:** só compras ENTREGUE entram; o valor é a soma de preço × quantidade dos itens da categoria, sem frete e sem desconto de cupom; o mês é o da data da compra.
- **Categoria do livro:** campo único, sem tabela própria.
- **Capa do livro:** o DRS não prevê capa; o sistema gera uma capa padrão.

## Limitações conhecidas

- A senha do cliente é gravada sem criptografia (RNF0033 não atendido).
- Não há login nem autenticação. O administrador é definido no front-end pelo e-mail fixo `admin@entrelinhas.com`, e só a
  análise de vendas confere na API o cabeçalho `X-Perfil: admin`, que não é segurança real.
- Endereços não podem ser editados nem excluídos; só adicionados.
- A exportação dos dados do gráfico para planilha (RF0058) não foi implementada.
- O modelo de linguagem do chat não está no repositório e precisa existir no Ollama local.

## Autor

**Matheus Gobetti da Silva**, estudante de Tecnologia na Fatec.
GitHub: [@Gobettii](https://github.com/Gobettii)

## Licença

Projeto acadêmico, sem licença de uso definida.
