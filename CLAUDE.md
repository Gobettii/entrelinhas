# Entrelinhas: contexto do projeto

E-commerce de livros (projeto acadêmico, Fatec, disciplina LES, prof. Rodrigo Rocha Silva).
A única referência de requisitos é o DRS (`docs/DRS_LES_2_2026.docx`). Toda decisão deve ser rastreável a um ID do DRS.
Idioma: português (BR) em mensagens de tela, erros da API, commits e conversa.

## Stack e estrutura
- Backend: `backend/Entrelinhas.Api`, ASP.NET Core .NET 10 Web API, EF Core + Npgsql (PostgreSQL), API em http://localhost:5128/api.
  Camadas: Controller -> Service (interface + implementação, `AddScoped` no Program.cs) -> `ApplicationDbContext`.
  Regra de negócio violada: `throw new ValidacaoException("mensagem")` -> HTTP 400 com texto puro.
  DTOs em `DTOs/` (create/update/response). Nunca devolver entidades direto (ciclos, senha, CVV).
  `SaveChangesAsync` do DbContext grava `LogOperacao` (RNF0012), excluindo campos com "Senha" e "CodigoSeguranca".
  Mudou modelo: criar migration (`dotnet ef migrations add Nome`) e aplicar (`dotnet ef database update`). `dotnet run` não tem hot reload: reiniciar a API.
- Frontend: `frontend/src`, React + TypeScript + Vite + MUI, contexts em `contexts/`, axios em `services/api.ts`, http://localhost:5173.
  Sessão só em memória (sem localStorage). Admin = e-mail `admin@entrelinhas.com`. Não há login real nem autenticação nos endpoints.
- Testes: Cypress em `frontend/cypress/e2e` (rodar dentro de `frontend`), xUnit planejado.

## O que já existe (não quebrar)
CRUD de Cliente (endereços, cartões), livros e entrada em estoque, cupons, frete (RF0034: tarifa por região do 1º dígito do CEP + R$ 2,00 por unidade),
carrinho (hoje só no estado React), checkout (endereço, pagamento com cartões e cupons), criação de pedido em transação única com status EM PROCESSAMENTO.
Regras já implementadas: RN0031, RN0033, RN0034, RN0035, RN0036 (hoje o cupom de diferença nasce na criação do pedido), RN0023, RN0024, RN0025.
`cypress/e2e/pedido.cy.ts` tem 14 testes passando; os outros 4 arquivos são do CRUD de cliente.

## Entrega atual (prazo 10/11/2026 19:00, online com o professor): análise de vendas por categoria
Ciclo completo da venda (seção seguinte) já está concluído e serve de base: pedidos, status até ENTREGUE, itens e categorias existem.

Requisitos: RF0055 (histórico por período), RNF0043 (gráfico de linhas), RNF0011 (consulta em até 1 s).
Extras do DRS que vamos implementar por serem baratos: RF0056 (data fim não anterior ao início), RN0072 (período de 1 a 24 meses), RN0073 (mês sem venda = R$ 0,00), RNF0044 (eixo e valores em R$ no formato brasileiro).
Fora de escopo: comparação por produto, exportação (RF0058), projeções, IA, outros indicadores.

Critérios fixados pelo professor para esta atividade: só categorias; só perfil administrador; eixo X por mês/ano; SÓ compras ENTREGUE entram (o DRS RN0074 diria APROVADA, EM TRANSPORTE e ENTREGUE: o enunciado manda, declarar isso); medida = valor total das vendas em reais.

### Decisões de projeto (combinadas)
1. Valor da categoria no mês = soma de preço unitário x quantidade dos itens daquela categoria em pedidos ENTREGUE, sem frete e sem desconto de cupom.
2. O mês de uma venda é o da data da compra (`Pedido.DataCriacao`), não o da entrega.
3. Pedido que sai de ENTREGUE (EM TROCA, TROCADO) deixa de contar.
4. Endpoint `GET /api/analise/vendas?inicio=2026-01&fim=2026-06&categorias=A&categorias=B` -> meses (lista `yyyy-MM`) e uma série por categoria, com 0 nos meses sem venda. Também `GET /api/categorias` (categorias distintas dos livros, ordenadas).
5. RNF0011: uma única query agrupada no banco (categoria, mês), índices em `Pedido.Status` e `Pedido.DataCriacao`, sem N+1 e sem carregar entidades na memória (usar projeção/`GroupBy` traduzido para SQL). O teste mede o tempo e exige < 1000 ms.
6. Acesso: sem login real. Rota do frontend visível/acessível só para o admin (`admin@entrelinhas.com`), outros perfis são redirecionados. O endpoint responde 403 sem o cabeçalho `X-Perfil: admin`, enviado pelo frontend quando a sessão é admin. Declarar que não é segurança real.
7. Gráfico: Recharts, `LineChart` com uma linha por categoria, legenda, tooltip e eixo Y em R$. Abaixo do gráfico, tabela com os valores (mês x categoria) com `data-testid`, para o Cypress conferir os números sem ler SVG.
8. Validações na tela e na API: início e fim obrigatórios, fim não anterior ao início, período de 1 a 24 meses, ao menos 1 categoria. Mensagens em português.
9. Massa de dados: seed só em Development (endpoint `POST /api/dev/seed-analise`, idempotente) que cria clientes, livros em 3 ou mais categorias e pedidos em vários meses com status variados (ENTREGUE e outros). Os testes usam essa massa e criam seus próprios pedidos para os cenários 5 e 6, com data de compra controlada.

### Marcos (um de cada vez; Cypress 3 vezes seguidas ao final)
1. Endpoint de análise, categorias, índices, seed. Cenários 1, 5, 6, 8.
2. Tela do admin: datas, seleção de categorias, gráfico, tabela, validações. Cenários 2, 3, 4.
3. Controle de acesso e teste com perfil cliente. Cenário 7.
4. Os 8 testes Cypress em `cypress/e2e/analise-vendas.cy.ts`.
5. Roteiro de fala e slides, se pedidos.

### Cenários obrigatórios (testes automatizados, demonstrados online)
1 uma categoria em período válido, valores mensais iguais à soma das vendas ENTREGUE na base (conferir contra a API/seed) |
2 comparação entre duas ou mais categorias |
3 gráfico de linhas com valores em reais por mês (linhas = nº de categorias selecionadas) |
4 alterar data de início ou fim muda o resultado |
5 compra com status diferente de ENTREGUE não é contabilizada |
6 compra que passa a ENTREGUE dentro do período aparece na consulta seguinte (usar o fluxo real do admin: despachar e entregar) |
7 acesso permitido ao admin e negado a outro perfil |
8 resposta da consulta em até 1 segundo (medir no `cy.request` e na tela).

## Ciclo completo da venda (CONCLUÍDO, contexto)
Enunciado do professor: carrinho -> compra -> aprovação -> despacho -> entrega -> troca -> cupom -> reentrada no estoque.
Tudo deve ser demonstrado por testes Cypress automatizados (os 11 cenários abaixo). Estorno no cartão e recusa de troca NÃO entram.

### IDs: o enunciado usa números diferentes do DRS. Usar os do DRS nos testes e comentários
Finalizar compra RF0038 | Despachar RF0039 | Entregue RF0040 | Solicitar troca RF0041 | Autorizar RF0042 | Visualizar trocas RF0043 |
Confirmar recebimento RF0044 | Cupom após recebimento RF0045 | Bloqueio RN0044 | Retirar item do carrinho RN0045 | Notificação da troca RN0046 |
Baixa de estoque RF0053/RN0028 | Reentrada RF0054 | Validar pagamento RN0037 | Aprovada/Reprovada RN0038 | Carrinho expirado RNF0042 | Revalidar estoque RN0032.
Extras do DRS: RN0044 avisa o cliente 5 min antes de expirar; RF0044 exige o admin informar se os itens voltam ao estoque.

### Decisões de projeto (já combinadas)
1. Aprovação na mesma requisição da finalização, em duas etapas gravadas: nasce EM PROCESSAMENTO, vira APROVADA/REPROVADA. Manter histórico de status.
2. `OperadoraSimulada` (classe estática, substituta do gateway, permitido pelo comentário do professor na RN0037): reprova cartão terminado em `0000`. Também revalida cupons (validade e veracidade).
3. Estoque disponível = estoque - itens em carrinhos ativos - itens de pedidos EM PROCESSAMENTO. Baixa real só na aprovação (RN0028). Reprovada: nada baixa, cupons usados são liberados.
4. Cupom de diferença (RN0036) passa a ser gerado só na aprovação.
5. Carrinho no servidor: item com `ExpiraEm`, prazo em `appsettings` (`Carrinho:TempoBloqueioMinutos`), contado do último item incluído. Expiração avaliada lazy ao ler o carrinho. Itens expirados aparecem no carrinho, botão comprar desabilitado, re-adicionar rebloqueia.
6. Para testar expiração: `POST /api/carrinho/{clienteId}/simular-expiracao`, só em Development.
7. Troca: entidade `PedidoTroca` (tipo Item ou Compra, status EM TROCA, TROCA AUTORIZADA, TROCADO, itens, `RetornaEstoque`). Troca de compra inteira também move o Pedido para EM TROCA. Só pedido ENTREGUE pode ser trocado (RN0043).
8. Cupom de troca gerado = soma de preço x quantidade dos itens trocados, sem frete.
9. Notificações: tabela (cliente, mensagem, lida, data) + sino na NavBar.
10. Endpoints de admin abertos (sem auth), declarar isso na apresentação.

### Marcos (um de cada vez; cada um termina com Cypress passando 3 vezes seguidas)
- A: status novos, histórico, operadora simulada, baixa na aprovação, cupom de diferença só na aprovação, ajustar os 14 testes atuais. Cenários 1 a 5.
- B: admin lista pedidos, despacha, confirma entrega; "Meus pedidos" real (hoje mock). Cenário 7.
- C: troca completa, notificação, cupons reais, uso do cupom em nova compra. Cenários 8 a 11.
- D: carrinho no servidor, bloqueio com expiração e aviso, revalidação de estoque (RN0032). Cenário 6. Fazer por último, migration separada.

### Cenários obrigatórios (testes funcionais automatizados)
1 compra aprovada com um cartão | 2 dois cartões, tentativa de pagar menos de R$ 10 em um (bloqueada) | 3 cupom promocional + cartão com menos de R$ 10 (permitido) |
4 cupons de troca acima do valor, com cupom de diferença | 5 compra REPROVADA, itens desbloqueados, sem baixa | 6 expiração do bloqueio, itens removidos, botão desabilitado |
7 admin: APROVADA -> EM TRANSPORTE -> ENTREGUE | 8 troca de pedido não ENTREGUE bloqueada | 9 troca de um item e de compra inteira |
10 fluxo da troca completo (solicitação, admin vê, autoriza com notificação, confirma recebimento, cupom, reentrada) | 11 uso do cupom de troca em nova compra.

## Convenções de teste Cypress
- Elementos por `data-testid`. Dados de apoio por `cy.request` na API, com helpers idempotentes. Nomes únicos com `Date.now()`.
- `cy.visit` só na primeira página; depois navegar por links (sessão em memória).
- Select do MUI: clicar e `cy.contains("li", ...)`. Snackbars (`#notistack-snackbar`) cobrem botões: esperar sumir antes de clicar.
- Teste não pode passar só uma vez: sem dependência de ordem nem de dados sujos.

## Como trabalhar comigo (Matheus)
- Antes de cada marco, explicar em poucas linhas o que vai ser feito e por quê. Depois implementar, rodar `dotnet build` e os testes, e mostrar o resultado.
- Mostrar ou resumir cada mudança por arquivo. Não refatorar fora do escopo do marco.
- Se algo não estiver no DRS, não inventar: listar como decisão declarada.
- Fora de escopo: estorno financeiro no cartão, recusa de troca pelo admin.