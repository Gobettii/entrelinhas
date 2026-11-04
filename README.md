# Entrelinhas

E-commerce de livros desenvolvido como projeto acadêmico da disciplina **Laboratório de Engenharia de Software (LES)**, na Fatec. O sistema cobre o ciclo completo da venda, do cadastro do cliente à troca, mais a análise gerencial de vendas, seguindo o documento de requisitos (DRS) da disciplina.

> Projeto acadêmico: não há autenticação real, e o pagamento é simulado. Veja [Decisões de projeto](#decisões-de-projeto).

## Funcionalidades

**Cliente**
- Cadastro com endereços de cobrança e entrega e cartões de crédito (um preferencial), consulta com filtros, alteração, inativação e reativação
- Catálogo de livros e carrinho, com validação de estoque
- Compra: frete por região do CEP, endereço cadastrado ou novo, pagamento com um ou mais cartões e cupons
- Consulta de pedidos, solicitação de troca, notificações e cupons de troca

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

## Tecnologias

| Camada | Tecnologias |
|---|---|
| Frontend | React, TypeScript, Vite, Material UI, Recharts |
| Backend | ASP.NET Core (.NET 10) Web API, Entity Framework Core, Npgsql |
| Banco de dados | PostgreSQL |
| Testes | Cypress (interface, ponta a ponta) |

Arquitetura do backend: `Controller → Service → DbContext`, com DTOs de entrada e saída. Regras de negócio violadas lançam `ValidacaoException` e a API responde HTTP 400 com a mensagem.

## Estrutura

```
entrelinhas/
├── backend/Entrelinhas.Api/    # API (Controllers, Services, Models, DTOs, Data, Migrations)
├── frontend/                   # React + TypeScript (src/) e testes Cypress (cypress/e2e/)
└── docs/                       # DRS e documentação da disciplina
```

## Como executar

### Pré-requisitos
- [.NET SDK 10](https://dotnet.microsoft.com/download)
- [Node.js](https://nodejs.org/) LTS
- [PostgreSQL](https://www.postgresql.org/download/)
- Ferramenta do EF Core: `dotnet tool install --global dotnet-ef`

### 1. Banco de dados e API

1. Crie um banco vazio no PostgreSQL (por exemplo, `entrelinhas`).
2. Copie `backend/Entrelinhas.Api/appsettings.example.json` para `appsettings.Development.json` e ajuste a string de conexão:

   ```json
   {
     "ConnectionStrings": {
       "DefaultConnection": "Host=localhost;Port=5432;Database=entrelinhas;Username=postgres;Password=SUA_SENHA_AQUI"
     }
   }
   ```
3. Aplique as migrations e inicie a API:

   ```bash
   cd backend/Entrelinhas.Api
   dotnet ef database update
   dotnet run
   ```
   A API sobe em `http://localhost:5128` (documento OpenAPI em `/openapi/v1.json`).
4. Cadastre as bandeiras de cartão aceitas (RN0025), que a aplicação consulta:

   ```sql
   INSERT INTO "Bandeiras" ("Nome") VALUES ('Visa'), ('Mastercard'), ('Elo');
   ```

> A API não recarrega sozinha: após alterar o código, pare e rode `dotnet run` de novo.

### 2. Frontend

```bash
cd frontend
npm install
npm run dev
```
Acesse `http://localhost:5173`.

### Perfis de uso
Não há login. O perfil **administrador** é a sessão iniciada com o e-mail `admin@entrelinhas.com`; qualquer outro cliente cadastrado usa o perfil de cliente.

## Testes

Os testes ponta a ponta usam Cypress e simulam o usuário real. Com a API e o frontend rodando:

```bash
cd frontend
npx cypress open   # modo interativo
npx cypress run    # linha de comando
```

Arquivos em `frontend/cypress/e2e/`:

| Arquivo | Cobre |
|---|---|
| `cadastro-cliente.cy.ts`, `validacoes-cliente.cy.ts` | Cadastro de cliente e regras RN0021, RN0022, RN0025, RF0027, unicidade de CPF e e-mail |
| `gerenciamento-cliente.cy.ts`, `perfil-cliente.cy.ts` | Alteração, consulta, inativação e perfil (RF0022 a RF0026) |
| `pedido.cy.ts` | Carrinho, endereço, frete, pagamento e regras de cupom (RN0031, RN0033 a RN0036) |
| `analise-vendas.cy.ts` | Análise de vendas por categoria (RF0055, RNF0043, RNF0011) |

Convenções: elementos por `data-testid`, dados de apoio criados por `cy.request` na API, nomes únicos por execução e testes independentes entre si.

## Requisitos e rastreabilidade

Cada funcionalidade e cada teste referencia o ID do requisito no DRS (`docs/`), por exemplo RF0031 (carrinho), RN0036 (cupom de troca) e RNF0043 (gráfico de linhas).

## Decisões de projeto

- **Frete (RF0034):** tarifa por região (1º dígito do CEP) mais R$ 2,00 por unidade.
- **Pagamento (RN0037):** a operadora de cartão é simulada por uma classe do sistema, como o DRS permite. Em produção seria substituída por um gateway de pagamento.
- **Sem autenticação:** o perfil administrador é identificado pela sessão da tela e por um cabeçalho (`X-Perfil: admin`) nos endpoints de análise. Isso atende ao critério acadêmico, mas não é segurança real.
- **Análise de vendas:** só compras ENTREGUE entram; o valor é a soma de preço × quantidade dos itens da categoria, sem frete e sem desconto de cupom; o mês é o da data da compra.
- **Categoria do livro:** campo único, sem tabela própria.
- **Capa do livro:** o DRS não prevê capa; o sistema gera uma capa padrão.

## Autor

**Matheus Gobetti da Silva**, estudante de Tecnologia na Fatec.
GitHub: [@Gobettii](https://github.com/Gobettii)

## Licença

Projeto acadêmico, sem licença de uso definida.
