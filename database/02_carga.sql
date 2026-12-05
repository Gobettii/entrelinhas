-- =============================================================================
-- Entrelinhas - 02_carga.sql
-- Dados de apresentação (fictícios), gerados pelos seeds do próprio sistema:
--   * POST /api/dev/seed-analise (massa da análise de vendas, cliente CLI-SEED-ANALISE);
--   * dotnet run -- --seed-chatbot (catálogo de 46 livros, clientes S001 a S010 e compras);
--   * cliente admin@entrelinhas.com e cupons PROMO15 e TROCA40, criados pela API;
--   * bandeiras de cartão de Bandeiras-Visa.sql.
-- Não contém dados de __EFMigrationsHistory, LogsOperacao nem ItensCarrinho.
--
-- Ordem de execução, em um banco vazio:
--   1. database/01_criacao.sql  (estrutura)
--   2. database/02_carga.sql    (este arquivo)
-- Exemplo: psql -v ON_ERROR_STOP=1 -d <banco> -f database/02_carga.sql
--
-- Gerado em 2026-12-04 com pg_dump --data-only --column-inserts --no-owner --no-privileges.
-- =============================================================================

--
-- PostgreSQL database dump
--


-- Dumped from database version 18.6
-- Dumped by pg_dump version 18.6

SET statement_timeout = 0;
SET lock_timeout = 0;
SET idle_in_transaction_session_timeout = 0;
SET client_encoding = 'UTF8';
SET standard_conforming_strings = on;
SELECT pg_catalog.set_config('search_path', '', false);
SET check_function_bodies = false;
SET xmloption = content;
SET client_min_messages = warning;
SET row_security = off;

--
-- Data for Name: Bandeiras; Type: TABLE DATA; Schema: public; Owner: -
--

INSERT INTO public."Bandeiras" ("Id", "Nome") VALUES (1, 'Visa');
INSERT INTO public."Bandeiras" ("Id", "Nome") VALUES (2, 'Mastercard');
INSERT INTO public."Bandeiras" ("Id", "Nome") VALUES (3, 'Elo');


--
-- Data for Name: Clientes; Type: TABLE DATA; Schema: public; Owner: -
--

INSERT INTO public."Clientes" ("Id", "Codigo", "Nome", "Genero", "DataNascimento", "Cpf", "Email", "SenhaHash", "TelefoneTipo", "TelefoneDdd", "TelefoneNumero", "Ativo", "Ranking") VALUES (1, 'CLI-SEED-ANALISE', 'Cliente Massa Análise', 'Feminino', '1988-03-14', '52998224725', 'seed.analise@entrelinhas.com', 'seed', 'Celular', '11', '977776666', true, 0);
INSERT INTO public."Clientes" ("Id", "Codigo", "Nome", "Genero", "DataNascimento", "Cpf", "Email", "SenhaHash", "TelefoneTipo", "TelefoneDdd", "TelefoneNumero", "Ativo", "Ranking") VALUES (2, 'S001', 'Ana Beatriz Souza', 'Feminino', '1981-02-10', '90000791954', 's001@seed.entrelinhas.test', 'SEED-SEM-LOGIN', 'Celular', '11', '900000001', true, 0);
INSERT INTO public."Clientes" ("Id", "Codigo", "Nome", "Genero", "DataNascimento", "Cpf", "Email", "SenhaHash", "TelefoneTipo", "TelefoneDdd", "TelefoneNumero", "Ativo", "Ranking") VALUES (3, 'S002', 'Bruno Carvalho Lima', 'Masculino', '1982-03-10', '90001583891', 's002@seed.entrelinhas.test', 'SEED-SEM-LOGIN', 'Celular', '11', '900000002', true, 0);
INSERT INTO public."Clientes" ("Id", "Codigo", "Nome", "Genero", "DataNascimento", "Cpf", "Email", "SenhaHash", "TelefoneTipo", "TelefoneDdd", "TelefoneNumero", "Ativo", "Ranking") VALUES (4, 'S003', 'Carla Mendes', 'Feminino', '1983-04-10', '90002375729', 's003@seed.entrelinhas.test', 'SEED-SEM-LOGIN', 'Celular', '11', '900000003', true, 0);
INSERT INTO public."Clientes" ("Id", "Codigo", "Nome", "Genero", "DataNascimento", "Cpf", "Email", "SenhaHash", "TelefoneTipo", "TelefoneDdd", "TelefoneNumero", "Ativo", "Ranking") VALUES (5, 'S004', 'Diego Ferreira', 'Masculino', '1984-05-10', '90003167666', 's004@seed.entrelinhas.test', 'SEED-SEM-LOGIN', 'Celular', '11', '900000004', true, 0);
INSERT INTO public."Clientes" ("Id", "Codigo", "Nome", "Genero", "DataNascimento", "Cpf", "Email", "SenhaHash", "TelefoneTipo", "TelefoneDdd", "TelefoneNumero", "Ativo", "Ranking") VALUES (6, 'S005', 'Elisa Nogueira', 'Feminino', '1985-06-10', '90003959503', 's005@seed.entrelinhas.test', 'SEED-SEM-LOGIN', 'Celular', '11', '900000005', true, 0);
INSERT INTO public."Clientes" ("Id", "Codigo", "Nome", "Genero", "DataNascimento", "Cpf", "Email", "SenhaHash", "TelefoneTipo", "TelefoneDdd", "TelefoneNumero", "Ativo", "Ranking") VALUES (7, 'S006', 'Fábio Ramos', 'Masculino', '1986-07-10', '90004751477', 's006@seed.entrelinhas.test', 'SEED-SEM-LOGIN', 'Celular', '11', '900000006', true, 0);
INSERT INTO public."Clientes" ("Id", "Codigo", "Nome", "Genero", "DataNascimento", "Cpf", "Email", "SenhaHash", "TelefoneTipo", "TelefoneDdd", "TelefoneNumero", "Ativo", "Ranking") VALUES (8, 'S007', 'Gabriela Torres', 'Feminino', '1987-08-10', '90005543304', 's007@seed.entrelinhas.test', 'SEED-SEM-LOGIN', 'Celular', '11', '900000007', true, 0);
INSERT INTO public."Clientes" ("Id", "Codigo", "Nome", "Genero", "DataNascimento", "Cpf", "Email", "SenhaHash", "TelefoneTipo", "TelefoneDdd", "TelefoneNumero", "Ativo", "Ranking") VALUES (9, 'S008', 'Henrique Dias', 'Masculino', '1988-09-10', '90006335241', 's008@seed.entrelinhas.test', 'SEED-SEM-LOGIN', 'Celular', '11', '900000008', true, 0);
INSERT INTO public."Clientes" ("Id", "Codigo", "Nome", "Genero", "DataNascimento", "Cpf", "Email", "SenhaHash", "TelefoneTipo", "TelefoneDdd", "TelefoneNumero", "Ativo", "Ranking") VALUES (10, 'S009', 'Isabela Martins', 'Feminino', '1989-10-10', '90007127189', 's009@seed.entrelinhas.test', 'SEED-SEM-LOGIN', 'Celular', '11', '900000009', true, 0);
INSERT INTO public."Clientes" ("Id", "Codigo", "Nome", "Genero", "DataNascimento", "Cpf", "Email", "SenhaHash", "TelefoneTipo", "TelefoneDdd", "TelefoneNumero", "Ativo", "Ranking") VALUES (11, 'S010', 'João Pedro Alves', 'Masculino', '1990-11-10', '90007919018', 's010@seed.entrelinhas.test', 'SEED-SEM-LOGIN', 'Celular', '11', '900000010', true, 0);
INSERT INTO public."Clientes" ("Id", "Codigo", "Nome", "Genero", "DataNascimento", "Cpf", "Email", "SenhaHash", "TelefoneTipo", "TelefoneDdd", "TelefoneNumero", "Ativo", "Ranking") VALUES (12, '', 'Admin', 'Masculino', '1990-01-01', '11144477735', 'admin@entrelinhas.com', 'Senha@123', 'Celular', '11', '988887777', true, 0);


--
-- Data for Name: CartaoCreditos; Type: TABLE DATA; Schema: public; Owner: -
--

INSERT INTO public."CartaoCreditos" ("Id", "ClienteId", "NumeroCartao", "NomeImpresso", "Bandeira", "CodigoSeguranca", "Preferencial", "DataValidade") VALUES (1, 1, '4111111111111111', 'MASSA ANALISE', 'Visa', '123', true, '2030-12-31');
INSERT INTO public."CartaoCreditos" ("Id", "ClienteId", "NumeroCartao", "NomeImpresso", "Bandeira", "CodigoSeguranca", "Preferencial", "DataValidade") VALUES (2, 12, '4111111111111111', 'Titular Visa', 'Visa', '123', true, '2030-12-31');


--
-- Data for Name: Cupons; Type: TABLE DATA; Schema: public; Owner: -
--

INSERT INTO public."Cupons" ("Id", "Codigo", "Tipo", "Valor", "ClienteId", "Utilizado") VALUES (1, 'PROMO15', 1, 15, 1, false);
INSERT INTO public."Cupons" ("Id", "Codigo", "Tipo", "Valor", "ClienteId", "Utilizado") VALUES (2, 'TROCA40', 0, 40, 1, false);


--
-- Data for Name: Enderecos; Type: TABLE DATA; Schema: public; Owner: -
--

INSERT INTO public."Enderecos" ("Id", "ClienteId", "Nome", "Tipo", "TipoResidencia", "TipoLogradouro", "Logradouro", "Numero", "Bairro", "Cep", "Cidade", "Estado", "Pais", "Observacoes", "Complemento") VALUES (1, 1, 'Casa', 0, 'Casa', 'Avenida', 'Paulista', '1000', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL, '');
INSERT INTO public."Enderecos" ("Id", "ClienteId", "Nome", "Tipo", "TipoResidencia", "TipoLogradouro", "Logradouro", "Numero", "Bairro", "Cep", "Cidade", "Estado", "Pais", "Observacoes", "Complemento") VALUES (2, 1, 'Trabalho', 1, 'Casa', 'Avenida', 'Paulista', '1000', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL, '');
INSERT INTO public."Enderecos" ("Id", "ClienteId", "Nome", "Tipo", "TipoResidencia", "TipoLogradouro", "Logradouro", "Numero", "Bairro", "Cep", "Cidade", "Estado", "Pais", "Observacoes", "Complemento") VALUES (3, 12, 'Casa', 0, 'Casa', 'Rua', 'Rua Teste', '100', 'Centro', '01000-000', 'Sao Paulo', 'SP', 'Brasil', '', '');
INSERT INTO public."Enderecos" ("Id", "ClienteId", "Nome", "Tipo", "TipoResidencia", "TipoLogradouro", "Logradouro", "Numero", "Bairro", "Cep", "Cidade", "Estado", "Pais", "Observacoes", "Complemento") VALUES (4, 12, 'Trabalho', 1, 'Comercial', 'Avenida', 'Brigadeiro', '200', 'Bela Vista', '01310-000', 'Sao Paulo', 'SP', 'Brasil', '', '');


--
-- Data for Name: GruposPrecificacao; Type: TABLE DATA; Schema: public; Owner: -
--

INSERT INTO public."GruposPrecificacao" ("Id", "Nome", "MargemPercentual") VALUES (1, 'Padrão', 30.0) ON CONFLICT DO NOTHING;
INSERT INTO public."GruposPrecificacao" ("Id", "Nome", "MargemPercentual") VALUES (2, 'Premium', 50.0) ON CONFLICT DO NOTHING;


--
-- Data for Name: Livros; Type: TABLE DATA; Schema: public; Owner: -
--

INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (1, 'LIV-SEED-E7F465', 'Autor da Massa', 'Fantasia', 2024, 'O Reino de Vidro', 'Editora Entrelinhas', '1', '9783710495831', 240, 'Livro da massa de dados da análise de vendas (Fantasia).', 21, 14, 0.4, 2, 1, '7891501039617', true, 20, 40.00, 52.00);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (2, 'LIV-SEED-644AE4', 'Autor da Massa', 'Fantasia', 2024, 'Crônicas do Vale Partido', 'Editora Entrelinhas', '1', '9784352645548', 240, 'Livro da massa de dados da análise de vendas (Fantasia).', 21, 14, 0.4, 2, 1, '7897122535663', true, 20, 55.00, 71.50);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (3, 'LIV-SEED-0F1713', 'Autor da Massa', 'Biografia', 2024, 'Vidas em Papel', 'Editora Entrelinhas', '1', '9784460439192', 240, 'Livro da massa de dados da análise de vendas (Biografia).', 21, 14, 0.4, 2, 1, '7897362172657', true, 20, 62.50, 81.25);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (4, 'LIV-SEED-8AB19F', 'Autor da Massa', 'Poesia', 2024, 'Versos de Inverno', 'Editora Entrelinhas', '1', '9782197342630', 240, 'Livro da massa de dados da análise de vendas (Poesia).', 21, 14, 0.4, 2, 1, '7891344145894', true, 20, 28.00, 36.40);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (5, 'SEED-001', 'J.R.R. Tolkien', 'Fantasia', 1937, 'O Hobbit', 'Editora Exemplo', '1ª edição', '9780000000019', 310, 'Bilbo Bolseiro deixa o conforto do lar e parte numa aventura com anões em busca de um tesouro guardado por um dragão.', 21, 14, 0.4, 3, 1, '9780000000019', true, 20, 23.10, 38.50);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (6, 'SEED-002', 'J.R.R. Tolkien', 'Fantasia', 1954, 'A Sociedade do Anel', 'Editora Exemplo', '1ª edição', '9780000000026', 576, 'Frodo herda um anel perigoso e forma uma sociedade para destruí-lo antes que o Senhor do Escuro o recupere.', 21, 14, 0.4, 3, 1, '9780000000026', true, 20, 32.68, 54.46);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (7, 'SEED-003', 'Patrick Rothfuss', 'Fantasia', 2007, 'O Nome do Vento', 'Editora Exemplo', '1ª edição', '9780000000033', 662, 'Kvothe, um lendário aventureiro, conta como um órfão talentoso virou mago, músico e alvo de lendas.', 21, 14, 0.4, 3, 1, '9780000000033', true, 15, 35.77, 59.62);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (8, 'SEED-004', 'George R.R. Martin', 'Fantasia', 1996, 'A Guerra dos Tronos', 'Editora Exemplo', '1ª edição', '9780000000040', 592, 'Nobres famílias disputam o Trono de Ferro enquanto uma ameaça antiga desperta no Norte gelado.', 21, 14, 0.4, 3, 1, '9780000000040', true, 18, 33.25, 55.42);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (9, 'SEED-005', 'Brandon Sanderson', 'Fantasia', 2006, 'Mistborn: O Império Final', 'Editora Exemplo', '1ª edição', '9780000000057', 576, 'Em um império de cinzas, uma jovem ladra descobre poderes mágicos e se junta a uma rebelião contra o imortal tirano.', 21, 14, 0.4, 3, 1, '9780000000057', true, 14, 32.68, 54.46);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (10, 'SEED-006', 'C.S. Lewis', 'Fantasia', 1950, 'O Leão, a Feiticeira e o Guarda-Roupa', 'Editora Exemplo', '1ª edição', '9780000000064', 208, 'Quatro irmãos atravessam um guarda-roupa e chegam a Nárnia, terra encantada presa a um inverno eterno.', 21, 14, 0.4, 3, 1, '9780000000064', true, 25, 19.43, 32.38);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (11, 'SEED-007', 'Rick Riordan', 'Fantasia', 2005, 'Percy Jackson e o Ladrão de Raios', 'Editora Exemplo', '1ª edição', '9780000000071', 400, 'Percy descobre ser filho de um deus grego e precisa recuperar o raio roubado de Zeus para evitar uma guerra.', 21, 14, 0.4, 3, 1, '9780000000071', true, 0, 26.34, 43.90);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (12, 'SEED-008', 'Stephen King', 'Terror', 1986, 'It - A Coisa', 'Editora Exemplo', '1ª edição', '9780000000088', 1104, 'Sete amigos enfrentam na infância uma entidade que assume a forma de seus piores medos e voltam adultos para detê-la.', 21, 14, 0.4, 3, 1, '9780000000088', true, 10, 51.68, 86.14);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (13, 'SEED-009', 'Stephen King', 'Terror', 1977, 'O Iluminado', 'Editora Exemplo', '1ª edição', '9780000000095', 464, 'Jack aceita ser zelador de um hotel isolado no inverno, e a presença sinistra do lugar ameaça sua família.', 21, 14, 0.4, 3, 1, '9780000000095', true, 16, 28.64, 47.74);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (14, 'SEED-010', 'Bram Stoker', 'Terror', 1897, 'Drácula', 'Editora Exemplo', '1ª edição', '9780000000101', 352, 'Jonathan Harker visita um misterioso conde da Transilvânia e descobre um vampiro disposto a invadir a Inglaterra.', 21, 14, 0.4, 3, 1, '9780000000101', true, 20, 24.61, 41.02);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (15, 'SEED-011', 'Mary Shelley', 'Terror', 1818, 'Frankenstein', 'Editora Exemplo', '1ª edição', '9780000000118', 280, 'O cientista Victor Frankenstein dá vida a uma criatura e se vê perseguido pelas consequências de sua ambição.', 21, 14, 0.4, 3, 1, '9780000000118', true, 22, 22.02, 36.70);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (16, 'SEED-012', 'William Peter Blatty', 'Terror', 1971, 'O Exorcista', 'Editora Exemplo', '1ª edição', '9780000000125', 400, 'Uma mãe luta para salvar a filha de 12 anos, possuída por uma força maligna, com a ajuda de dois padres.', 21, 14, 0.4, 3, 1, '9780000000125', true, 12, 26.34, 43.90);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (17, 'SEED-013', 'Shirley Jackson', 'Terror', 1959, 'A Assombração da Casa da Colina', 'Editora Exemplo', '1ª edição', '9780000000132', 240, 'Quatro pessoas passam o verão numa casa com fama de assombrada, e o lugar começa a escolher sua vítima.', 21, 14, 0.4, 3, 1, '9780000000132', true, 15, 20.58, 34.30);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (18, 'SEED-014', 'Stephen King', 'Terror', 1974, 'Carrie, a Estranha', 'Editora Exemplo', '1ª edição', '9780000000149', 272, 'Uma adolescente tímida e dominada pela mãe fanática descobre poderes telecinéticos e sofre uma humilhação.', 21, 14, 0.4, 3, 1, '9780000000149', false, 0, 21.73, 36.22);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (19, 'SEED-015', 'Frank Herbert', 'Ficção Científica', 1965, 'Duna', 'Editora Exemplo', '1ª edição', '9780000000156', 688, 'Paul Atreides assume o destino de sua família no deserto de Arrakis, único lugar onde nasce a especiaria mais valiosa.', 21, 14, 0.4, 3, 1, '9780000000156', true, 18, 36.71, 61.18);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (20, 'SEED-016', 'William Gibson', 'Ficção Científica', 1984, 'Neuromancer', 'Editora Exemplo', '1ª edição', '9780000000163', 320, 'Um hacker decadente é contratado para uma invasão que envolve inteligências artificiais e o ciberespaço.', 21, 14, 0.4, 3, 1, '9780000000163', true, 14, 23.46, 39.10);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (21, 'SEED-017', 'Isaac Asimov', 'Ficção Científica', 1951, 'Fundação', 'Editora Exemplo', '1ª edição', '9780000000170', 256, 'Um matemático prevê a queda do Império Galáctico e cria uma fundação para encurtar milênios de barbárie.', 21, 14, 0.4, 3, 1, '9780000000170', true, 17, 21.16, 35.26);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (22, 'SEED-018', 'George Orwell', 'Ficção Científica', 1949, '1984', 'Editora Exemplo', '1ª edição', '9780000000187', 416, 'Winston vive sob o olhar do Grande Irmão e arrisca tudo ao desafiar o Partido que controla fatos e pensamentos.', 21, 14, 0.4, 3, 1, '9780000000187', true, 30, 26.92, 44.86);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (23, 'SEED-019', 'Aldous Huxley', 'Ficção Científica', 1932, 'Admirável Mundo Novo', 'Editora Exemplo', '1ª edição', '9780000000194', 312, 'Numa sociedade que troca a liberdade pela felicidade programada, um homem criado fora dela questiona o sistema.', 21, 14, 0.4, 3, 1, '9780000000194', true, 19, 23.17, 38.62);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (24, 'SEED-020', 'Douglas Adams', 'Ficção Científica', 1979, 'O Guia do Mochileiro das Galáxias', 'Editora Exemplo', '1ª edição', '9780000000200', 208, 'Pouco antes de a Terra ser demolida, Arthur Dent foge pelo espaço com um amigo alienígena e um guia muito útil.', 21, 14, 0.4, 3, 1, '9780000000200', true, 21, 19.43, 32.38);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (25, 'SEED-021', 'Isaac Asimov', 'Ficção Científica', 1950, 'Eu, Robô', 'Editora Exemplo', '1ª edição', '9780000000217', 320, 'Contos sobre robôs e as três leis da robótica, contados pela psicóloga que acompanhou sua evolução.', 21, 14, 0.4, 3, 1, '9780000000217', true, 16, 23.46, 39.10);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (26, 'SEED-022', 'Agatha Christie', 'Policial', 1934, 'Assassinato no Expresso do Oriente', 'Editora Exemplo', '1ª edição', '9780000000224', 256, 'Preso por uma nevasca num trem de luxo, o detetive Hercule Poirot investiga um assassinato com muitos suspeitos.', 21, 14, 0.4, 3, 1, '9780000000224', true, 20, 21.16, 35.26);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (27, 'SEED-023', 'Dan Brown', 'Policial', 2003, 'O Código Da Vinci', 'Editora Exemplo', '1ª edição', '9780000000231', 480, 'Um professor de simbologia é arrastado por um assassinato no Louvre e por um segredo guardado há séculos.', 21, 14, 0.4, 3, 1, '9780000000231', true, 25, 29.22, 48.70);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (28, 'SEED-024', 'Gillian Flynn', 'Policial', 2012, 'Garota Exemplar', 'Editora Exemplo', '1ª edição', '9780000000248', 424, 'No dia do aniversário de casamento, Amy desaparece, e todas as suspeitas recaem sobre o marido.', 21, 14, 0.4, 3, 1, '9780000000248', true, 15, 27.20, 45.34);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (29, 'SEED-025', 'Thomas Harris', 'Policial', 1988, 'O Silêncio dos Inocentes', 'Editora Exemplo', '1ª edição', '9780000000255', 368, 'Uma agente do FBI pede ajuda ao brilhante e perigoso Hannibal Lecter para capturar um serial killer.', 21, 14, 0.4, 3, 1, '9780000000255', true, 13, 25.19, 41.98);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (30, 'SEED-026', 'Arthur Conan Doyle', 'Policial', 1887, 'Um Estudo em Vermelho', 'Editora Exemplo', '1ª edição', '9780000000262', 176, 'Sherlock Holmes e o dr. Watson se conhecem e investigam um misterioso crime numa casa abandonada em Londres.', 21, 14, 0.4, 3, 1, '9780000000262', true, 18, 18.28, 30.46);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (31, 'SEED-027', 'Arthur Conan Doyle', 'Policial', 1902, 'O Cão dos Baskerville', 'Editora Exemplo', '1ª edição', '9780000000279', 224, 'Holmes investiga a lenda de um cão sobrenatural que assombra uma família nos pântanos de Dartmoor.', 21, 14, 0.4, 3, 1, '9780000000279', true, 17, 20.00, 33.34);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (32, 'SEED-028', 'Agatha Christie', 'Policial', 1939, 'E Não Sobrou Nenhum', 'Editora Exemplo', '1ª edição', '9780000000286', 272, 'Dez desconhecidos são convidados para uma ilha, e um por um começa a morrer, seguindo uma antiga cantiga.', 21, 14, 0.4, 3, 1, '9780000000286', true, 19, 21.73, 36.22);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (33, 'SEED-029', 'Jane Austen', 'Romance', 1813, 'Orgulho e Preconceito', 'Editora Exemplo', '1ª edição', '9780000000293', 424, 'Elizabeth Bennet e o orgulhoso sr. Darcy precisam superar as primeiras impressões e as pressões da sociedade.', 21, 14, 0.4, 3, 1, '9780000000293', true, 24, 27.20, 45.34);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (34, 'SEED-030', 'Machado de Assis', 'Romance', 1899, 'Dom Casmurro', 'Editora Exemplo', '1ª edição', '9780000000309', 256, 'Bentinho relembra a paixão por Capitu e a dúvida que consumiu seu casamento: teria ela o traído?', 21, 14, 0.4, 3, 1, '9780000000309', true, 26, 21.16, 35.26);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (35, 'SEED-031', 'John Green', 'Romance', 2012, 'A Culpa é das Estrelas', 'Editora Exemplo', '1ª edição', '9780000000316', 288, 'Hazel e Gus, jovens que enfrentam o câncer, vivem uma história de amor marcada por humor e perdas.', 21, 14, 0.4, 3, 1, '9780000000316', true, 28, 22.31, 37.18);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (36, 'SEED-032', 'Jojo Moyes', 'Romance', 2012, 'Como Eu Era Antes de Você', 'Editora Exemplo', '1ª edição', '9780000000323', 320, 'Louisa aceita o emprego de cuidadora de um homem tetraplégico, e os dois transformam a vida um do outro.', 21, 14, 0.4, 3, 1, '9780000000323', true, 17, 23.46, 39.10);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (37, 'SEED-033', 'Charlotte Brontë', 'Romance', 1847, 'Jane Eyre', 'Editora Exemplo', '1ª edição', '9780000000330', 592, 'Órfã e independente, Jane se torna governanta numa mansão misteriosa e se apaixona pelo patrão.', 21, 14, 0.4, 3, 1, '9780000000330', true, 12, 33.25, 55.42);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (38, 'SEED-034', 'Emily Brontë', 'Romance', 1847, 'O Morro dos Ventos Uivantes', 'Editora Exemplo', '1ª edição', '9780000000347', 368, 'A paixão destrutiva entre Heathcliff e Catherine atravessa gerações nas charnecas da Inglaterra.', 21, 14, 0.4, 3, 1, '9780000000347', true, 14, 25.19, 41.98);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (39, 'SEED-035', 'Antoine de Saint-Exupéry', 'Clássicos', 1943, 'O Pequeno Príncipe', 'Editora Exemplo', '1ª edição', '9780000000354', 96, 'Um piloto perdido no deserto conhece um menino de outro planeta que lhe ensina sobre amizade e o essencial.', 21, 14, 0.4, 3, 1, '9780000000354', true, 40, 15.40, 25.66);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (40, 'SEED-036', 'Franz Kafka', 'Clássicos', 1915, 'A Metamorfose', 'Editora Exemplo', '1ª edição', '9780000000361', 96, 'Gregor Samsa acorda transformado em um inseto gigante e vê a família se afastar dele.', 21, 14, 0.4, 3, 1, '9780000000361', true, 22, 15.40, 25.66);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (41, 'SEED-037', 'Ernest Hemingway', 'Clássicos', 1952, 'O Velho e o Mar', 'Editora Exemplo', '1ª edição', '9780000000378', 128, 'Um velho pescador cubano trava uma luta de três dias com um enorme marlim no mar aberto.', 21, 14, 0.4, 3, 1, '9780000000378', true, 20, 16.55, 27.58);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (42, 'SEED-038', 'Machado de Assis', 'Clássicos', 1881, 'Memórias Póstumas de Brás Cubas', 'Editora Exemplo', '1ª edição', '9780000000385', 256, 'Brás Cubas narra sua vida depois de morto, com ironia e humor ácido sobre a sociedade do século XIX.', 21, 14, 0.4, 3, 1, '9780000000385', true, 23, 21.16, 35.26);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (43, 'SEED-039', 'João Guimarães Rosa', 'Clássicos', 1956, 'Grande Sertão: Veredas', 'Editora Exemplo', '1ª edição', '9780000000392', 624, 'O ex-jagunço Riobaldo conta sua vida de lutas, amor e pacto no sertão, numa linguagem inventiva.', 21, 14, 0.4, 3, 1, '9780000000392', true, 10, 34.40, 57.34);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (44, 'SEED-040', 'Aluísio Azevedo', 'Clássicos', 1890, 'O Cortiço', 'Editora Exemplo', '1ª edição', '9780000000408', 272, 'A vida dos moradores de um cortiço carioca revela a ambição, a miséria e as desigualdades do Rio antigo.', 21, 14, 0.4, 3, 1, '9780000000408', true, 18, 21.73, 36.22);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (45, 'SEED-041', 'James Clear', 'Autoajuda', 2018, 'Hábitos Atômicos', 'Editora Exemplo', '1ª edição', '9780000000415', 320, 'Um método prático para criar bons hábitos e abandonar os ruins com pequenas mudanças diárias.', 21, 14, 0.4, 3, 1, '9780000000415', true, 35, 23.46, 39.10);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (46, 'SEED-042', 'Charles Duhigg', 'Autoajuda', 2012, 'O Poder do Hábito', 'Editora Exemplo', '1ª edição', '9780000000422', 408, 'Explica como os hábitos funcionam no cérebro e como transformá-los na vida pessoal e profissional.', 21, 14, 0.4, 3, 1, '9780000000422', true, 19, 26.63, 44.38);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (47, 'SEED-043', 'Carol Dweck', 'Autoajuda', 2006, 'Mindset', 'Editora Exemplo', '1ª edição', '9780000000439', 312, 'A psicóloga mostra como a mentalidade de crescimento influencia o aprendizado, o trabalho e os relacionamentos.', 21, 14, 0.4, 3, 1, '9780000000439', true, 18, 23.17, 38.62);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (48, 'SEED-044', 'Mark Manson', 'Autoajuda', 2016, 'A Sutil Arte de Ligar o F*da-se', 'Editora Exemplo', '1ª edição', '9780000000446', 224, 'Uma abordagem direta e bem-humorada sobre escolher o que importa e aceitar as limitações.', 21, 14, 0.4, 3, 1, '9780000000446', true, 22, 20.00, 33.34);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (49, 'SEED-045', 'Robert Kiyosaki', 'Autoajuda', 1997, 'Pai Rico, Pai Pobre', 'Editora Exemplo', '1ª edição', '9780000000453', 336, 'O autor compara a visão de dois pais sobre dinheiro e apresenta lições de educação financeira.', 21, 14, 0.4, 3, 1, '9780000000453', true, 27, 24.04, 40.06);
INSERT INTO public."Livros" ("Id", "Codigo", "Autor", "Categoria", "Ano", "Titulo", "Editora", "Edicao", "Isbn", "NumeroPaginas", "Sinopse", "Altura", "Largura", "Peso", "Profundidade", "GrupoPrecificacaoId", "CodigoBarras", "Ativo", "QuantidadeEstoque", "ValorCustoMaximo", "PrecoVenda") VALUES (50, 'SEED-046', 'George S. Clason', 'Autoajuda', 1926, 'O Homem Mais Rico da Babilônia', 'Editora Exemplo', '1ª edição', '9780000000460', 160, 'Parábolas ambientadas na antiga Babilônia ensinam princípios simples para poupar e multiplicar o dinheiro.', 21, 14, 0.4, 3, 1, '9780000000460', true, 31, 17.70, 29.50);


--
-- Data for Name: EntradasEstoque; Type: TABLE DATA; Schema: public; Owner: -
--



--
-- Data for Name: VersoesModelo; Type: TABLE DATA; Schema: public; Owner: -
--



--
-- Data for Name: MensagensChat; Type: TABLE DATA; Schema: public; Owner: -
--



--
-- Data for Name: FeedbacksResposta; Type: TABLE DATA; Schema: public; Owner: -
--



--
-- Data for Name: Pedidos; Type: TABLE DATA; Schema: public; Owner: -
--

INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (1, 1, '2025-11-10 12:00:00-03', 4, 52.00, 14.00, 66.00, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (2, 1, '2025-11-15 12:00:00-03', 4, 81.25, 14.00, 95.25, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (3, 1, '2025-11-20 12:00:00-03', 4, 124.80, 18.00, 142.80, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (4, 1, '2025-11-05 12:00:00-03', 1, 71.50, 14.00, 85.50, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (5, 1, '2025-11-08 12:00:00-03', 2, 162.50, 16.00, 178.50, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (6, 1, '2025-12-10 12:00:00-03', 4, 104.00, 16.00, 120.00, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (7, 1, '2025-12-20 12:00:00-03', 4, 124.80, 18.00, 142.80, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (8, 1, '2025-12-05 12:00:00-03', 1, 71.50, 14.00, 85.50, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (9, 1, '2025-12-12 12:00:00-03', 3, 36.40, 14.00, 50.40, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (10, 1, '2026-01-10 12:00:00-03', 4, 156.00, 18.00, 174.00, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (11, 1, '2026-01-15 12:00:00-03', 4, 81.25, 14.00, 95.25, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (12, 1, '2026-01-20 12:00:00-03', 4, 124.80, 18.00, 142.80, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (13, 1, '2026-01-05 12:00:00-03', 1, 71.50, 14.00, 85.50, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (14, 1, '2026-02-10 12:00:00-03', 4, 52.00, 14.00, 66.00, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (15, 1, '2026-02-05 12:00:00-03', 1, 71.50, 14.00, 85.50, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (16, 1, '2026-02-08 12:00:00-03', 2, 162.50, 16.00, 178.50, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (17, 1, '2026-02-12 12:00:00-03', 3, 36.40, 14.00, 50.40, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (18, 1, '2026-03-10 12:00:00-03', 4, 104.00, 16.00, 120.00, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (19, 1, '2026-03-15 12:00:00-03', 4, 81.25, 14.00, 95.25, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (20, 1, '2026-03-20 12:00:00-03', 4, 124.80, 18.00, 142.80, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (21, 1, '2026-03-05 12:00:00-03', 1, 71.50, 14.00, 85.50, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (22, 1, '2026-03-25 12:00:00-03', 7, 143.00, 16.00, 159.00, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (23, 1, '2026-04-10 12:00:00-03', 4, 156.00, 18.00, 174.00, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (24, 1, '2026-04-20 12:00:00-03', 4, 124.80, 18.00, 142.80, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (25, 1, '2026-04-05 12:00:00-03', 1, 71.50, 14.00, 85.50, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (26, 1, '2026-04-12 12:00:00-03', 3, 36.40, 14.00, 50.40, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (27, 1, '2026-05-10 12:00:00-03', 4, 52.00, 14.00, 66.00, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (28, 1, '2026-05-15 12:00:00-03', 4, 81.25, 14.00, 95.25, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (29, 1, '2026-05-20 12:00:00-03', 4, 124.80, 18.00, 142.80, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (30, 1, '2026-05-05 12:00:00-03', 1, 71.50, 14.00, 85.50, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (31, 1, '2026-05-08 12:00:00-03', 2, 162.50, 16.00, 178.50, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (32, 1, '2026-06-10 12:00:00-03', 4, 104.00, 16.00, 120.00, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (33, 1, '2026-06-05 12:00:00-03', 1, 71.50, 14.00, 85.50, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (34, 1, '2026-06-12 12:00:00-03', 3, 36.40, 14.00, 50.40, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (35, 1, '2026-07-10 12:00:00-03', 4, 156.00, 18.00, 174.00, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (36, 1, '2026-07-15 12:00:00-03', 4, 81.25, 14.00, 95.25, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (37, 1, '2026-07-20 12:00:00-03', 4, 124.80, 18.00, 142.80, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (38, 1, '2026-07-05 12:00:00-03', 1, 71.50, 14.00, 85.50, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (39, 1, '2026-08-10 12:00:00-03', 4, 52.00, 14.00, 66.00, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (40, 1, '2026-08-20 12:00:00-03', 4, 124.80, 18.00, 142.80, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (41, 1, '2026-08-05 12:00:00-03', 1, 71.50, 14.00, 85.50, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (42, 1, '2026-08-08 12:00:00-03', 2, 162.50, 16.00, 178.50, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (43, 1, '2026-08-12 12:00:00-03', 3, 36.40, 14.00, 50.40, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (44, 1, '2026-09-10 12:00:00-03', 4, 104.00, 16.00, 120.00, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (45, 1, '2026-09-15 12:00:00-03', 4, 81.25, 14.00, 95.25, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (46, 1, '2026-09-20 12:00:00-03', 4, 124.80, 18.00, 142.80, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (47, 1, '2026-09-05 12:00:00-03', 1, 71.50, 14.00, 85.50, 'Trabalho', 'Comercial', 'Avenida', 'Paulista', '1000', '', 'Bela Vista', '01310-100', 'Sao Paulo', 'SP', 'Brasil', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (48, 2, '2026-03-10 12:00:00-03', 4, 38.50, 0, 38.50, '', '', '', '', '', '', '', '', '', '', '', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (49, 2, '2026-05-02 12:00:00-03', 4, 61.18, 0, 61.18, '', '', '', '', '', '', '', '', '', '', '', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (50, 2, '2026-07-15 12:00:00-03', 4, 39.10, 0, 39.10, '', '', '', '', '', '', '', '', '', '', '', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (51, 2, '2026-09-20 12:00:00-03', 4, 54.46, 0, 54.46, '', '', '', '', '', '', '', '', '', '', '', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (52, 3, '2026-02-18 12:00:00-03', 4, 41.02, 0, 41.02, '', '', '', '', '', '', '', '', '', '', '', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (53, 3, '2026-04-25 12:00:00-03', 4, 47.74, 0, 47.74, '', '', '', '', '', '', '', '', '', '', '', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (54, 3, '2026-06-30 12:00:00-03', 4, 45.34, 0, 45.34, '', '', '', '', '', '', '', '', '', '', '', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (55, 3, '2026-09-08 12:00:00-03', 4, 36.22, 0, 36.22, '', '', '', '', '', '', '', '', '', '', '', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (56, 4, '2026-03-05 12:00:00-03', 4, 45.34, 0, 45.34, '', '', '', '', '', '', '', '', '', '', '', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (57, 4, '2026-04-12 12:00:00-03', 4, 35.26, 0, 35.26, '', '', '', '', '', '', '', '', '', '', '', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (58, 4, '2026-06-22 12:00:00-03', 4, 55.42, 0, 55.42, '', '', '', '', '', '', '', '', '', '', '', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (59, 4, '2026-08-30 12:00:00-03', 4, 25.66, 0, 25.66, '', '', '', '', '', '', '', '', '', '', '', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (60, 4, '2026-10-02 12:00:00-03', 4, 37.18, 0, 37.18, '', '', '', '', '', '', '', '', '', '', '', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (61, 5, '2026-01-20 12:00:00-03', 4, 39.10, 0, 39.10, '', '', '', '', '', '', '', '', '', '', '', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (62, 5, '2026-03-18 12:00:00-03', 4, 38.62, 0, 38.62, '', '', '', '', '', '', '', '', '', '', '', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (63, 5, '2026-06-05 12:00:00-03', 4, 44.38, 0, 44.38, '', '', '', '', '', '', '', '', '', '', '', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (64, 5, '2026-09-14 12:00:00-03', 4, 40.06, 0, 40.06, '', '', '', '', '', '', '', '', '', '', '', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (65, 6, '2026-02-02 12:00:00-03', 4, 32.38, 0, 32.38, '', '', '', '', '', '', '', '', '', '', '', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (66, 6, '2026-04-20 12:00:00-03', 4, 59.62, 0, 59.62, '', '', '', '', '', '', '', '', '', '', '', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (67, 6, '2026-08-11 12:00:00-03', 4, 55.42, 0, 55.42, '', '', '', '', '', '', '', '', '', '', '', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (68, 7, '2026-03-03 12:00:00-03', 4, 35.26, 0, 35.26, '', '', '', '', '', '', '', '', '', '', '', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (69, 7, '2026-05-19 12:00:00-03', 4, 39.10, 0, 39.10, '', '', '', '', '', '', '', '', '', '', '', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (70, 7, '2026-08-02 12:00:00-03', 4, 44.86, 0, 44.86, '', '', '', '', '', '', '', '', '', '', '', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (71, 7, '2026-10-10 12:00:00-03', 4, 38.62, 0, 38.62, '', '', '', '', '', '', '', '', '', '', '', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (72, 8, '2026-02-27 12:00:00-03', 4, 86.14, 0, 86.14, '', '', '', '', '', '', '', '', '', '', '', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (73, 8, '2026-05-30 12:00:00-03', 4, 34.30, 0, 34.30, '', '', '', '', '', '', '', '', '', '', '', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (74, 8, '2026-09-01 12:00:00-03', 4, 36.70, 0, 36.70, '', '', '', '', '', '', '', '', '', '', '', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (75, 9, '2026-01-12 12:00:00-03', 4, 30.46, 0, 30.46, '', '', '', '', '', '', '', '', '', '', '', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (76, 9, '2026-03-29 12:00:00-03', 4, 33.34, 0, 33.34, '', '', '', '', '', '', '', '', '', '', '', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (77, 9, '2026-07-07 12:00:00-03', 4, 35.26, 0, 35.26, '', '', '', '', '', '', '', '', '', '', '', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (78, 9, '2026-10-15 12:00:00-03', 4, 41.98, 0, 41.98, '', '', '', '', '', '', '', '', '', '', '', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (79, 10, '2026-04-04 12:00:00-03', 4, 25.66, 0, 25.66, '', '', '', '', '', '', '', '', '', '', '', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (80, 10, '2026-06-18 12:00:00-03', 4, 27.58, 0, 27.58, '', '', '', '', '', '', '', '', '', '', '', NULL);
INSERT INTO public."Pedidos" ("Id", "ClienteId", "DataCriacao", "Status", "Subtotal", "Frete", "Total", "EnderecoEntrega_Nome", "EnderecoEntrega_TipoResidencia", "EnderecoEntrega_TipoLogradouro", "EnderecoEntrega_Logradouro", "EnderecoEntrega_Numero", "EnderecoEntrega_Complemento", "EnderecoEntrega_Bairro", "EnderecoEntrega_Cep", "EnderecoEntrega_Cidade", "EnderecoEntrega_Estado", "EnderecoEntrega_Pais", "CupomTrocaGeradoId") VALUES (81, 10, '2026-09-25 12:00:00-03', 4, 29.50, 0, 29.50, '', '', '', '', '', '', '', '', '', '', '', NULL);


--
-- Data for Name: HistoricosStatusPedido; Type: TABLE DATA; Schema: public; Owner: -
--

INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (1, 1, 0, '2025-11-10 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (2, 1, 1, '2025-11-11 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (3, 1, 3, '2025-11-12 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (4, 1, 4, '2025-11-13 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (5, 2, 0, '2025-11-15 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (6, 2, 1, '2025-11-16 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (7, 2, 3, '2025-11-17 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (8, 2, 4, '2025-11-18 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (9, 3, 0, '2025-11-20 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (10, 3, 1, '2025-11-21 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (11, 3, 3, '2025-11-22 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (12, 3, 4, '2025-11-23 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (13, 4, 0, '2025-11-05 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (14, 4, 1, '2025-11-06 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (15, 5, 0, '2025-11-08 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (16, 5, 2, '2025-11-09 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (17, 6, 0, '2025-12-10 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (18, 6, 1, '2025-12-11 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (19, 6, 3, '2025-12-12 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (20, 6, 4, '2025-12-13 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (21, 7, 0, '2025-12-20 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (22, 7, 1, '2025-12-21 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (23, 7, 3, '2025-12-22 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (24, 7, 4, '2025-12-23 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (25, 8, 0, '2025-12-05 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (26, 8, 1, '2025-12-06 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (27, 9, 0, '2025-12-12 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (28, 9, 1, '2025-12-13 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (29, 9, 3, '2025-12-14 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (30, 10, 0, '2026-01-10 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (31, 10, 1, '2026-01-11 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (32, 10, 3, '2026-01-12 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (33, 10, 4, '2026-01-13 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (34, 11, 0, '2026-01-15 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (35, 11, 1, '2026-01-16 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (36, 11, 3, '2026-01-17 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (37, 11, 4, '2026-01-18 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (38, 12, 0, '2026-01-20 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (39, 12, 1, '2026-01-21 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (40, 12, 3, '2026-01-22 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (41, 12, 4, '2026-01-23 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (42, 13, 0, '2026-01-05 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (43, 13, 1, '2026-01-06 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (44, 14, 0, '2026-02-10 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (45, 14, 1, '2026-02-11 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (46, 14, 3, '2026-02-12 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (47, 14, 4, '2026-02-13 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (48, 15, 0, '2026-02-05 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (49, 15, 1, '2026-02-06 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (50, 16, 0, '2026-02-08 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (51, 16, 2, '2026-02-09 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (52, 17, 0, '2026-02-12 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (53, 17, 1, '2026-02-13 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (54, 17, 3, '2026-02-14 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (55, 18, 0, '2026-03-10 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (56, 18, 1, '2026-03-11 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (57, 18, 3, '2026-03-12 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (58, 18, 4, '2026-03-13 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (59, 19, 0, '2026-03-15 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (60, 19, 1, '2026-03-16 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (61, 19, 3, '2026-03-17 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (62, 19, 4, '2026-03-18 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (63, 20, 0, '2026-03-20 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (64, 20, 1, '2026-03-21 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (65, 20, 3, '2026-03-22 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (66, 20, 4, '2026-03-23 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (67, 21, 0, '2026-03-05 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (68, 21, 1, '2026-03-06 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (69, 22, 0, '2026-03-25 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (70, 22, 1, '2026-03-26 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (71, 22, 3, '2026-03-27 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (72, 22, 4, '2026-03-28 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (73, 22, 5, '2026-03-29 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (74, 22, 6, '2026-03-30 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (75, 22, 7, '2026-03-31 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (76, 23, 0, '2026-04-10 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (77, 23, 1, '2026-04-11 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (78, 23, 3, '2026-04-12 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (79, 23, 4, '2026-04-13 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (80, 24, 0, '2026-04-20 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (81, 24, 1, '2026-04-21 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (82, 24, 3, '2026-04-22 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (83, 24, 4, '2026-04-23 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (84, 25, 0, '2026-04-05 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (85, 25, 1, '2026-04-06 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (86, 26, 0, '2026-04-12 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (87, 26, 1, '2026-04-13 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (88, 26, 3, '2026-04-14 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (89, 27, 0, '2026-05-10 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (90, 27, 1, '2026-05-11 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (91, 27, 3, '2026-05-12 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (92, 27, 4, '2026-05-13 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (93, 28, 0, '2026-05-15 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (94, 28, 1, '2026-05-16 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (95, 28, 3, '2026-05-17 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (96, 28, 4, '2026-05-18 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (97, 29, 0, '2026-05-20 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (98, 29, 1, '2026-05-21 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (99, 29, 3, '2026-05-22 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (100, 29, 4, '2026-05-23 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (101, 30, 0, '2026-05-05 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (102, 30, 1, '2026-05-06 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (103, 31, 0, '2026-05-08 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (104, 31, 2, '2026-05-09 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (105, 32, 0, '2026-06-10 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (106, 32, 1, '2026-06-11 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (107, 32, 3, '2026-06-12 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (108, 32, 4, '2026-06-13 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (109, 33, 0, '2026-06-05 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (110, 33, 1, '2026-06-06 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (111, 34, 0, '2026-06-12 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (112, 34, 1, '2026-06-13 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (113, 34, 3, '2026-06-14 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (114, 35, 0, '2026-07-10 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (115, 35, 1, '2026-07-11 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (116, 35, 3, '2026-07-12 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (117, 35, 4, '2026-07-13 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (118, 36, 0, '2026-07-15 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (119, 36, 1, '2026-07-16 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (120, 36, 3, '2026-07-17 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (121, 36, 4, '2026-07-18 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (122, 37, 0, '2026-07-20 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (123, 37, 1, '2026-07-21 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (124, 37, 3, '2026-07-22 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (125, 37, 4, '2026-07-23 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (126, 38, 0, '2026-07-05 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (127, 38, 1, '2026-07-06 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (128, 39, 0, '2026-08-10 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (129, 39, 1, '2026-08-11 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (130, 39, 3, '2026-08-12 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (131, 39, 4, '2026-08-13 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (132, 40, 0, '2026-08-20 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (133, 40, 1, '2026-08-21 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (134, 40, 3, '2026-08-22 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (135, 40, 4, '2026-08-23 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (136, 41, 0, '2026-08-05 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (137, 41, 1, '2026-08-06 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (138, 42, 0, '2026-08-08 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (139, 42, 2, '2026-08-09 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (140, 43, 0, '2026-08-12 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (141, 43, 1, '2026-08-13 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (142, 43, 3, '2026-08-14 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (143, 44, 0, '2026-09-10 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (144, 44, 1, '2026-09-11 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (145, 44, 3, '2026-09-12 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (146, 44, 4, '2026-09-13 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (147, 45, 0, '2026-09-15 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (148, 45, 1, '2026-09-16 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (149, 45, 3, '2026-09-17 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (150, 45, 4, '2026-09-18 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (151, 46, 0, '2026-09-20 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (152, 46, 1, '2026-09-21 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (153, 46, 3, '2026-09-22 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (154, 46, 4, '2026-09-23 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (155, 47, 0, '2026-09-05 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (156, 47, 1, '2026-09-06 12:00:00-03', 'Massa de dados da análise de vendas.');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (157, 48, 4, '2026-03-10 12:00:00-03', 'Dados de desenvolvimento (seed do chatbot)');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (158, 49, 4, '2026-05-02 12:00:00-03', 'Dados de desenvolvimento (seed do chatbot)');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (159, 50, 4, '2026-07-15 12:00:00-03', 'Dados de desenvolvimento (seed do chatbot)');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (160, 51, 4, '2026-09-20 12:00:00-03', 'Dados de desenvolvimento (seed do chatbot)');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (161, 52, 4, '2026-02-18 12:00:00-03', 'Dados de desenvolvimento (seed do chatbot)');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (162, 53, 4, '2026-04-25 12:00:00-03', 'Dados de desenvolvimento (seed do chatbot)');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (163, 54, 4, '2026-06-30 12:00:00-03', 'Dados de desenvolvimento (seed do chatbot)');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (164, 55, 4, '2026-09-08 12:00:00-03', 'Dados de desenvolvimento (seed do chatbot)');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (165, 56, 4, '2026-03-05 12:00:00-03', 'Dados de desenvolvimento (seed do chatbot)');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (166, 57, 4, '2026-04-12 12:00:00-03', 'Dados de desenvolvimento (seed do chatbot)');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (167, 58, 4, '2026-06-22 12:00:00-03', 'Dados de desenvolvimento (seed do chatbot)');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (168, 59, 4, '2026-08-30 12:00:00-03', 'Dados de desenvolvimento (seed do chatbot)');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (169, 60, 4, '2026-10-02 12:00:00-03', 'Dados de desenvolvimento (seed do chatbot)');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (170, 61, 4, '2026-01-20 12:00:00-03', 'Dados de desenvolvimento (seed do chatbot)');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (171, 62, 4, '2026-03-18 12:00:00-03', 'Dados de desenvolvimento (seed do chatbot)');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (172, 63, 4, '2026-06-05 12:00:00-03', 'Dados de desenvolvimento (seed do chatbot)');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (173, 64, 4, '2026-09-14 12:00:00-03', 'Dados de desenvolvimento (seed do chatbot)');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (174, 65, 4, '2026-02-02 12:00:00-03', 'Dados de desenvolvimento (seed do chatbot)');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (175, 66, 4, '2026-04-20 12:00:00-03', 'Dados de desenvolvimento (seed do chatbot)');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (176, 67, 4, '2026-08-11 12:00:00-03', 'Dados de desenvolvimento (seed do chatbot)');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (177, 68, 4, '2026-03-03 12:00:00-03', 'Dados de desenvolvimento (seed do chatbot)');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (178, 69, 4, '2026-05-19 12:00:00-03', 'Dados de desenvolvimento (seed do chatbot)');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (179, 70, 4, '2026-08-02 12:00:00-03', 'Dados de desenvolvimento (seed do chatbot)');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (180, 71, 4, '2026-10-10 12:00:00-03', 'Dados de desenvolvimento (seed do chatbot)');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (181, 72, 4, '2026-02-27 12:00:00-03', 'Dados de desenvolvimento (seed do chatbot)');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (182, 73, 4, '2026-05-30 12:00:00-03', 'Dados de desenvolvimento (seed do chatbot)');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (183, 74, 4, '2026-09-01 12:00:00-03', 'Dados de desenvolvimento (seed do chatbot)');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (184, 75, 4, '2026-01-12 12:00:00-03', 'Dados de desenvolvimento (seed do chatbot)');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (185, 76, 4, '2026-03-29 12:00:00-03', 'Dados de desenvolvimento (seed do chatbot)');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (186, 77, 4, '2026-07-07 12:00:00-03', 'Dados de desenvolvimento (seed do chatbot)');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (187, 78, 4, '2026-10-15 12:00:00-03', 'Dados de desenvolvimento (seed do chatbot)');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (188, 79, 4, '2026-04-04 12:00:00-03', 'Dados de desenvolvimento (seed do chatbot)');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (189, 80, 4, '2026-06-18 12:00:00-03', 'Dados de desenvolvimento (seed do chatbot)');
INSERT INTO public."HistoricosStatusPedido" ("Id", "PedidoId", "Status", "DataHora", "Observacao") VALUES (190, 81, 4, '2026-09-25 12:00:00-03', 'Dados de desenvolvimento (seed do chatbot)');


--
-- Data for Name: ItensPedido; Type: TABLE DATA; Schema: public; Owner: -
--

INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (1, 1, 1, 1, 52.00);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (2, 2, 3, 1, 81.25);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (3, 3, 4, 2, 36.40);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (4, 3, 1, 1, 52.00);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (5, 4, 2, 1, 71.50);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (6, 5, 3, 2, 81.25);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (7, 6, 1, 2, 52.00);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (8, 7, 4, 2, 36.40);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (9, 7, 1, 1, 52.00);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (10, 8, 2, 1, 71.50);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (11, 9, 4, 1, 36.40);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (12, 10, 1, 3, 52.00);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (13, 11, 3, 1, 81.25);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (14, 12, 4, 2, 36.40);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (15, 12, 1, 1, 52.00);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (16, 13, 2, 1, 71.50);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (17, 14, 1, 1, 52.00);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (18, 15, 2, 1, 71.50);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (19, 16, 3, 2, 81.25);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (20, 17, 4, 1, 36.40);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (21, 18, 1, 2, 52.00);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (22, 19, 3, 1, 81.25);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (23, 20, 4, 2, 36.40);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (24, 20, 1, 1, 52.00);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (25, 21, 2, 1, 71.50);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (26, 22, 2, 2, 71.50);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (27, 23, 1, 3, 52.00);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (28, 24, 4, 2, 36.40);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (29, 24, 1, 1, 52.00);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (30, 25, 2, 1, 71.50);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (31, 26, 4, 1, 36.40);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (32, 27, 1, 1, 52.00);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (33, 28, 3, 1, 81.25);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (34, 29, 4, 2, 36.40);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (35, 29, 1, 1, 52.00);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (36, 30, 2, 1, 71.50);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (37, 31, 3, 2, 81.25);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (38, 32, 1, 2, 52.00);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (39, 33, 2, 1, 71.50);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (40, 34, 4, 1, 36.40);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (41, 35, 1, 3, 52.00);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (42, 36, 3, 1, 81.25);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (43, 37, 4, 2, 36.40);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (44, 37, 1, 1, 52.00);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (45, 38, 2, 1, 71.50);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (46, 39, 1, 1, 52.00);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (47, 40, 4, 2, 36.40);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (48, 40, 1, 1, 52.00);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (49, 41, 2, 1, 71.50);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (50, 42, 3, 2, 81.25);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (51, 43, 4, 1, 36.40);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (52, 44, 1, 2, 52.00);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (53, 45, 3, 1, 81.25);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (54, 46, 4, 2, 36.40);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (55, 46, 1, 1, 52.00);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (56, 47, 2, 1, 71.50);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (57, 48, 5, 1, 38.50);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (58, 49, 19, 1, 61.18);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (59, 50, 20, 1, 39.10);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (60, 51, 9, 1, 54.46);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (61, 52, 14, 1, 41.02);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (62, 53, 13, 1, 47.74);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (63, 54, 28, 1, 45.34);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (64, 55, 32, 1, 36.22);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (65, 56, 33, 1, 45.34);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (66, 57, 34, 1, 35.26);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (67, 58, 37, 1, 55.42);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (68, 59, 39, 1, 25.66);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (69, 60, 35, 1, 37.18);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (70, 61, 45, 1, 39.10);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (71, 62, 47, 1, 38.62);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (72, 63, 46, 1, 44.38);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (73, 64, 49, 1, 40.06);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (74, 65, 10, 1, 32.38);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (75, 66, 7, 1, 59.62);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (76, 67, 8, 1, 55.42);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (77, 68, 21, 1, 35.26);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (78, 69, 25, 1, 39.10);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (79, 70, 22, 1, 44.86);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (80, 71, 23, 1, 38.62);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (81, 72, 12, 1, 86.14);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (82, 73, 17, 1, 34.30);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (83, 74, 15, 1, 36.70);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (84, 75, 30, 1, 30.46);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (85, 76, 31, 1, 33.34);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (86, 77, 26, 1, 35.26);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (87, 78, 29, 1, 41.98);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (88, 79, 40, 1, 25.66);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (89, 80, 41, 1, 27.58);
INSERT INTO public."ItensPedido" ("Id", "PedidoId", "LivroId", "Quantidade", "PrecoUnitario") VALUES (90, 81, 50, 1, 29.50);


--
-- Data for Name: PedidosTroca; Type: TABLE DATA; Schema: public; Owner: -
--



--
-- Data for Name: ItensTroca; Type: TABLE DATA; Schema: public; Owner: -
--



--
-- Data for Name: Notificacoes; Type: TABLE DATA; Schema: public; Owner: -
--



--
-- Data for Name: PagamentosPedido; Type: TABLE DATA; Schema: public; Owner: -
--

INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (1, 1, 0, 66.00, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (2, 2, 0, 95.25, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (3, 3, 0, 142.80, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (4, 4, 0, 85.50, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (5, 5, 0, 178.50, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (6, 6, 0, 120.00, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (7, 7, 0, 142.80, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (8, 8, 0, 85.50, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (9, 9, 0, 50.40, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (10, 10, 0, 174.00, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (11, 11, 0, 95.25, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (12, 12, 0, 142.80, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (13, 13, 0, 85.50, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (14, 14, 0, 66.00, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (15, 15, 0, 85.50, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (16, 16, 0, 178.50, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (17, 17, 0, 50.40, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (18, 18, 0, 120.00, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (19, 19, 0, 95.25, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (20, 20, 0, 142.80, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (21, 21, 0, 85.50, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (22, 22, 0, 159.00, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (23, 23, 0, 174.00, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (24, 24, 0, 142.80, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (25, 25, 0, 85.50, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (26, 26, 0, 50.40, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (27, 27, 0, 66.00, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (28, 28, 0, 95.25, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (29, 29, 0, 142.80, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (30, 30, 0, 85.50, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (31, 31, 0, 178.50, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (32, 32, 0, 120.00, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (33, 33, 0, 85.50, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (34, 34, 0, 50.40, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (35, 35, 0, 174.00, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (36, 36, 0, 95.25, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (37, 37, 0, 142.80, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (38, 38, 0, 85.50, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (39, 39, 0, 66.00, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (40, 40, 0, 142.80, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (41, 41, 0, 85.50, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (42, 42, 0, 178.50, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (43, 43, 0, 50.40, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (44, 44, 0, 120.00, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (45, 45, 0, 95.25, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (46, 46, 0, 142.80, 'Visa final 1111');
INSERT INTO public."PagamentosPedido" ("Id", "PedidoId", "Tipo", "Valor", "Descricao") VALUES (47, 47, 0, 85.50, 'Visa final 1111');


--
-- Data for Name: PreferenciasCliente; Type: TABLE DATA; Schema: public; Owner: -
--

INSERT INTO public."PreferenciasCliente" ("Id", "ClienteId", "Tipo", "Valor", "Origem", "DataCriacao") VALUES (1, 2, 0, 'Fantasia', 0, '2026-12-04 10:37:26.465232-03');
INSERT INTO public."PreferenciasCliente" ("Id", "ClienteId", "Tipo", "Valor", "Origem", "DataCriacao") VALUES (2, 2, 0, 'Ficção Científica', 0, '2026-12-04 10:37:26.477304-03');
INSERT INTO public."PreferenciasCliente" ("Id", "ClienteId", "Tipo", "Valor", "Origem", "DataCriacao") VALUES (3, 3, 0, 'Terror', 0, '2026-12-04 10:37:26.604899-03');
INSERT INTO public."PreferenciasCliente" ("Id", "ClienteId", "Tipo", "Valor", "Origem", "DataCriacao") VALUES (4, 3, 0, 'Policial', 0, '2026-12-04 10:37:26.604946-03');
INSERT INTO public."PreferenciasCliente" ("Id", "ClienteId", "Tipo", "Valor", "Origem", "DataCriacao") VALUES (5, 3, 1, 'Stephen King', 0, '2026-12-04 10:37:26.604964-03');
INSERT INTO public."PreferenciasCliente" ("Id", "ClienteId", "Tipo", "Valor", "Origem", "DataCriacao") VALUES (6, 4, 0, 'Romance', 0, '2026-12-04 10:37:26.623244-03');
INSERT INTO public."PreferenciasCliente" ("Id", "ClienteId", "Tipo", "Valor", "Origem", "DataCriacao") VALUES (7, 4, 0, 'Clássicos', 0, '2026-12-04 10:37:26.623285-03');
INSERT INTO public."PreferenciasCliente" ("Id", "ClienteId", "Tipo", "Valor", "Origem", "DataCriacao") VALUES (8, 4, 1, 'Jane Austen', 0, '2026-12-04 10:37:26.623302-03');
INSERT INTO public."PreferenciasCliente" ("Id", "ClienteId", "Tipo", "Valor", "Origem", "DataCriacao") VALUES (9, 5, 0, 'Autoajuda', 0, '2026-12-04 10:37:26.649026-03');
INSERT INTO public."PreferenciasCliente" ("Id", "ClienteId", "Tipo", "Valor", "Origem", "DataCriacao") VALUES (10, 6, 0, 'Fantasia', 0, '2026-12-04 10:37:26.684219-03');
INSERT INTO public."PreferenciasCliente" ("Id", "ClienteId", "Tipo", "Valor", "Origem", "DataCriacao") VALUES (11, 6, 1, 'George R.R. Martin', 0, '2026-12-04 10:37:26.684259-03');
INSERT INTO public."PreferenciasCliente" ("Id", "ClienteId", "Tipo", "Valor", "Origem", "DataCriacao") VALUES (12, 7, 0, 'Ficção Científica', 0, '2026-12-04 10:37:26.704345-03');
INSERT INTO public."PreferenciasCliente" ("Id", "ClienteId", "Tipo", "Valor", "Origem", "DataCriacao") VALUES (13, 7, 1, 'Isaac Asimov', 0, '2026-12-04 10:37:26.704405-03');
INSERT INTO public."PreferenciasCliente" ("Id", "ClienteId", "Tipo", "Valor", "Origem", "DataCriacao") VALUES (14, 8, 0, 'Terror', 0, '2026-12-04 10:37:26.724925-03');
INSERT INTO public."PreferenciasCliente" ("Id", "ClienteId", "Tipo", "Valor", "Origem", "DataCriacao") VALUES (15, 9, 0, 'Policial', 0, '2026-12-04 10:37:26.756941-03');
INSERT INTO public."PreferenciasCliente" ("Id", "ClienteId", "Tipo", "Valor", "Origem", "DataCriacao") VALUES (16, 9, 0, 'Clássicos', 0, '2026-12-04 10:37:26.75699-03');
INSERT INTO public."PreferenciasCliente" ("Id", "ClienteId", "Tipo", "Valor", "Origem", "DataCriacao") VALUES (17, 9, 1, 'Agatha Christie', 0, '2026-12-04 10:37:26.757012-03');
INSERT INTO public."PreferenciasCliente" ("Id", "ClienteId", "Tipo", "Valor", "Origem", "DataCriacao") VALUES (18, 9, 1, 'Arthur Conan Doyle', 0, '2026-12-04 10:37:26.75703-03');
INSERT INTO public."PreferenciasCliente" ("Id", "ClienteId", "Tipo", "Valor", "Origem", "DataCriacao") VALUES (19, 10, 0, 'Clássicos', 0, '2026-12-04 10:37:26.780078-03');
INSERT INTO public."PreferenciasCliente" ("Id", "ClienteId", "Tipo", "Valor", "Origem", "DataCriacao") VALUES (20, 10, 0, 'Autoajuda', 0, '2026-12-04 10:37:26.780128-03');
INSERT INTO public."PreferenciasCliente" ("Id", "ClienteId", "Tipo", "Valor", "Origem", "DataCriacao") VALUES (21, 11, 0, 'Fantasia', 0, '2026-12-04 10:37:26.803351-03');


--
-- Name: Bandeiras_Id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public."Bandeiras_Id_seq"', 3, true);


--
-- Name: CartaoCreditos_Id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public."CartaoCreditos_Id_seq"', 2, true);


--
-- Name: Clientes_Id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public."Clientes_Id_seq"', 12, true);


--
-- Name: Cupons_Id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public."Cupons_Id_seq"', 2, true);


--
-- Name: Enderecos_Id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public."Enderecos_Id_seq"', 4, true);


--
-- Name: EntradasEstoque_Id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public."EntradasEstoque_Id_seq"', 1, false);


--
-- Name: FeedbacksResposta_Id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public."FeedbacksResposta_Id_seq"', 1, false);


--
-- Name: GruposPrecificacao_Id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public."GruposPrecificacao_Id_seq"', 3, false);


--
-- Name: HistoricosStatusPedido_Id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public."HistoricosStatusPedido_Id_seq"', 190, true);


--
-- Name: ItensCarrinho_Id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public."ItensCarrinho_Id_seq"', 1, false);


--
-- Name: ItensPedido_Id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public."ItensPedido_Id_seq"', 90, true);


--
-- Name: ItensTroca_Id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public."ItensTroca_Id_seq"', 1, false);


--
-- Name: Livros_Id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public."Livros_Id_seq"', 50, true);


--
-- Name: LogsOperacao_Id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public."LogsOperacao_Id_seq"', 580, true);


--
-- Name: MensagensChat_Id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public."MensagensChat_Id_seq"', 1, false);


--
-- Name: Notificacoes_Id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public."Notificacoes_Id_seq"', 1, false);


--
-- Name: PagamentosPedido_Id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public."PagamentosPedido_Id_seq"', 47, true);


--
-- Name: PedidosTroca_Id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public."PedidosTroca_Id_seq"', 1, false);


--
-- Name: Pedidos_Id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public."Pedidos_Id_seq"', 81, true);


--
-- Name: PreferenciasCliente_Id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public."PreferenciasCliente_Id_seq"', 21, true);


--
-- Name: VersoesModelo_Id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public."VersoesModelo_Id_seq"', 1, false);


--
-- PostgreSQL database dump complete
--


