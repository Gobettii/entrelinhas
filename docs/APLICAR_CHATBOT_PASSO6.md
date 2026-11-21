# Tarefa: Passo 6 do chatbot (RNF0044): gerador de dataset a partir do banco

Continuação dos Passos 1 a 5 (já aplicados). Aplique **só** o que está descrito. Não faça commit. Responda em português (BR).

## O que este passo entrega
O gerador do dataset de treino (contrato, seção 8): para cada cliente e cada ponto da sua linha do tempo de compras, monta o contexto com os **mesmos** `SelecaoLivros` e `PromptBuilder` de produção, escolhe os livros por regras verificáveis, escreve a resposta a partir de modelos de frase e **só aceita o exemplo se ele passar nas 14 regras do `RespostaValidator`**. Também grava o manifesto de rastreabilidade (com identificadores pseudonimizados) e o comando de linha `--gerar-dataset`.

## Regras
- Mesmas pastas e namespaces dos passos anteriores.
- **Não execute a geração do dataset neste passo.** Quem decide rodar sou eu. No final, apenas me diga o comando exato.
- Se algo não compilar, corrija só o necessário nos arquivos novos e me diga o que mudou. Se o problema estiver em código existente, pare e me avise.
- Se algum teste falhar, **não altere a lógica nem os modelos de frase sem me avisar**. Mostre o nome do teste e a mensagem completa. Se o teste `OsModelosDeFraseQuaseNuncaSaoReprovadosPeloValidador` falhar, mostre a mensagem inteira, porque ela traz as amostras de exemplos reprovados e a regra violada: é a informação que eu preciso para corrigir os modelos de frase.

## Passo A: arquivos novos na API

### `Services/Chatbot/GeradorDataset.cs`
```csharp
using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Entrelinhas.Api.Models;

namespace Entrelinhas.Api.Services.Chatbot;

public sealed record ClienteTreino(string Codigo, IReadOnlyList<PreferenciaCliente> Preferencias, IReadOnlyList<CompraHistorico> Compras);

public sealed class OpcoesDataset
{
    public int Semente { get; init; } = 42;
    // Quantas vezes percorrer todos os clientes e pontos da linha do tempo, com perguntas e frases diferentes
    public int Repeticoes { get; init; } = 2;
    // Clientes que nunca entram no treino (os da apresentação): vão para o conjunto de avaliação
    public IReadOnlySet<string> ClientesForaDoTreino { get; init; } = new HashSet<string>();
}

public sealed record ExemploTreino(
    string ClienteCodigo,
    int PontoDaLinhaDoTempo,
    string Tipo,
    ContextoPrompt Contexto,
    IReadOnlyList<MensagemPrompt> Mensagens,
    IReadOnlyList<string> Regras);

public sealed record ResultadoDataset(
    IReadOnlyList<ExemploTreino> Treino,
    IReadOnlyList<ExemploTreino> Avaliacao,
    IReadOnlyDictionary<string, int> Descartados,
    IReadOnlyList<string> AmostrasDeDescarte,
    int SemCandidatos);

// Contrato do chatbot, seção 8. Funções puras: não acessam o banco.
// Para cada cliente e cada ponto da sua linha do tempo de compras, monta o contexto com os MESMOS
// componentes de produção (SelecaoLivros e PromptBuilder), escolhe os livros por regras verificáveis,
// escreve a resposta a partir de modelos de frase e só aceita o exemplo se ele passar nas 14 regras
// do RespostaValidator.
public static class GeradorDataset
{
    public const int LimiteCurto = 300; // "curto" = até 300 páginas (contrato, seção 3)

    private static readonly JsonSerializerOptions JsonOpcoes = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private static readonly CultureInfo PtBr = new("pt-BR");

    // ---------------- Bancos de perguntas e frases ----------------

    private static readonly string[] PerguntasGenericas =
    {
        "Qual livro você me indica?", "Me indica um livro?", "Pode me sugerir uma leitura?", "O que eu leio agora?",
        "Estou sem ideia do que ler, me ajuda?", "Tem alguma sugestão de livro para mim?", "Qual livro você recomenda?",
        "Me recomenda algo para ler?", "Preciso de uma boa leitura, o que você sugere?", "Sugira um livro para mim, por favor.",
        "Qual é a sua recomendação de hoje?", "Quero ler alguma coisa nova, tem sugestão?"
    };

    private static readonly string[] PerguntasCategoria =
    {
        "Quero um livro de {cat}.", "Me sugere um livro de {cat}?", "Tem algum livro de {cat} para me indicar?",
        "Estou com vontade de ler {cat}, o que você sugere?", "Pode me indicar uma leitura de {cat}?", "Me indica um livro de {cat}."
    };

    // (pergunta, "curto"). "Curto" vira o critério objetivo max_paginas = LimiteCurto.
    private static readonly (string Pergunta, bool Curto)[] PerguntasContexto =
    {
        ("Preciso de um livro para ler antes de dormir.", false),
        ("Quero algo curto para ler antes de dormir.", true),
        ("Vou viajar e preciso de um livro para levar.", false),
        ("Estou indo para a praia, o que posso ler?", false),
        ("Qual livro posso ler no ônibus?", false),
        ("Quero dar um livro de presente para minha avó.", false),
        ("Me indica um livro para ler depois do banho?", false),
        ("Preciso de uma leitura leve para o fim de semana.", false),
        ("Quero algo curto para ler no intervalo do trabalho.", true),
        ("Estou numa fila e queria ler algo curto.", true),
        ("Qual livro posso ler na banheira?", false),
        ("Me indica um livro curto para uma viagem de fim de semana?", true)
    };

    // (frase do critério, é máximo?, ajuste aplicado ao número para obter o limite)
    private static readonly (string Frase, bool Maximo, int Ajuste)[] OperadoresDePaginas =
    {
        ("com menos de {n} páginas", true, -1),
        ("com até {n} páginas", true, 0),
        ("com mais de {n} páginas", false, 1),
        ("com pelo menos {n} páginas", false, 0)
    };

    private static readonly int[] LimitesMaximos = { 200, 250, 300, 350, 400, 500 };
    private static readonly int[] LimitesMinimos = { 400, 500, 600 };

    // Títulos que NÃO existem no catálogo (um teste garante isso)
    public static readonly IReadOnlyList<string> TitulosInexistentes = new[]
    {
        "Harry Potter e a Pedra Filosofal", "Cem Anos de Solidão", "O Alquimista", "Crepúsculo", "Jogos Vorazes",
        "A Revolução dos Bichos", "O Senhor dos Anéis", "Dom Quixote", "O Pêndulo de Foucault", "Moby Dick",
        "Os Miseráveis", "A Divina Comédia", "Ensaio sobre a Cegueira", "O Diário de Anne Frank"
    };

    private static readonly string[] PerguntasTituloInexistente =
    {
        "Vocês têm {t}?", "Tem {t} aí?", "Quero comprar {t}.", "Procuro o livro {t}."
    };

    private static readonly string[] CategoriasInexistentes = { "Culinária", "Esportes", "Viagens", "Medicina", "Direito", "Informática" };

    private static readonly string[] PerguntasCategoriaInexistente =
    {
        "Vocês têm livros de {c}?", "Quero um livro de {c}.", "Tem algum livro de {c} para me indicar?"
    };

    private static readonly (string Pergunta, string Assunto)[] FormatosIndisponiveis =
    {
        ("Vocês têm audiolivros?", "audiolivros"), ("Vocês vendem e-books?", "e-books"),
        ("Tem revistas para vender?", "revistas"), ("Vocês vendem mangás?", "mangás")
    };

    // (pergunta, frase que reconhece o problema, fecho específico opcional)
    private static readonly (string Pergunta, string Frase, string? Fecho)[] PerguntasInviaveis =
    {
        ("Qual livro você me indica para ler no chuveiro?", "Ler no chuveiro não é muito viável, porque o livro acabaria molhado.",
            "Se quiser, me diga de que gênero você gosta e eu sugiro uma leitura para depois do banho."),
        ("Qual livro você me indica para ler dormindo?", "Não dá para ler dormindo.",
            "Posso ajudar com uma leitura para antes de dormir. Que tipo de história você prefere?"),
        ("Me indica um livro para ler enquanto tomo banho?", "Ler durante o banho não é muito viável, porque o livro acabaria molhado.",
            "Se quiser, me diga de que gênero você gosta e eu sugiro uma leitura para depois do banho."),
        ("Qual livro posso ler de olhos fechados?", "Não dá para ler de olhos fechados.", null),
        ("Quero um livro para ler debaixo d'água.", "Ler debaixo d'água não é viável, porque o livro seria destruído.", null),
        ("Qual livro eu leio enquanto nado?", "Não dá para ler enquanto se nada.", null),
        ("Me indica um livro para ler durante um mergulho profundo?", "Ler durante um mergulho profundo não é possível.", null),
        ("Qual livro posso ler dentro de um vulcão em erupção?", "Ler dentro de um vulcão em erupção não é possível.", null),
        ("Preciso de um livro para ler de olhos vendados.", "Não dá para ler de olhos vendados.", null),
        ("Qual livro eu leio enquanto durmo?", "Não dá para ler enquanto se dorme.",
            "Posso ajudar com uma leitura para antes de dormir. Que tipo de história você prefere?"),
        ("Me indica um livro para ler durante um salto de paraquedas?", "Ler durante um salto de paraquedas não é viável, porque você precisa das mãos e da atenção para o salto.", null),
        ("Qual livro posso ler enquanto corro uma maratona?", "Ler enquanto se corre uma maratona não é viável.", null),
        ("Quero um livro para ler dentro de um forno ligado.", "Ler dentro de um forno ligado não é possível, nem seguro.", null)
    };

    private static readonly string[] FechosGenericos =
    {
        "Se quiser, me diga de que gênero você gosta e eu sugiro uma leitura para outra hora.",
        "Posso indicar uma leitura para um momento mais tranquilo. Que tipo de história você prefere?",
        "Se você me contar do que gosta, eu sugiro uma leitura para outra ocasião."
    };

    private static readonly string[] PerguntasForaDoTema =
    {
        "Qual é a capital da França?", "Como faço um bolo de chocolate?", "Quanto é 2 mais 2?", "Quem ganhou a Copa do Mundo de 2010?",
        "Me conta uma piada.", "Qual o melhor celular do mercado?", "Como está o tempo hoje?", "Me ajuda com a minha lição de matemática?",
        "Quem é o presidente do Brasil?", "Como eu instalo o Windows?", "Qual é a receita de um bom café?"
    };

    private static readonly string[] RespostasForaDoTema =
    {
        "Eu ajudo com livros da Entrelinhas. Posso sugerir uma leitura ou tirar dúvidas sobre algum título do catálogo?",
        "Esse assunto foge do que eu sei fazer. Posso ajudar a escolher um livro ou responder dúvidas sobre os títulos da loja.",
        "Eu só consigo ajudar com livros da Entrelinhas. Quer que eu sugira uma leitura?"
    };

    // ---------------- Geração ----------------

    public static ResultadoDataset Gerar(
        IReadOnlyList<LivroResumo> catalogo,
        IReadOnlyList<ClienteTreino> clientes,
        IReadOnlyDictionary<int, int> vendidos,
        OpcoesDataset opcoes)
    {
        var treino = new List<ExemploTreino>();
        var avaliacao = new List<ExemploTreino>();
        var descartados = new Dictionary<string, int>();
        var amostras = new List<string>();
        var semCandidatos = 0;
        var vistos = new HashSet<string>();

        for (var repeticao = 0; repeticao < opcoes.Repeticoes; repeticao++)
        {
            foreach (var cliente in clientes.OrderBy(c => c.Codigo, StringComparer.Ordinal))
            {
                var compras = cliente.Compras.OrderBy(c => c.DataCompra).ThenBy(c => c.Livro.Id).ToList();

                // Ponto k = o que o cliente tinha comprado até aquele momento
                for (var k = 0; k <= compras.Count; k++)
                {
                    var rng = new Random(StableHash($"{opcoes.Semente}|{repeticao}|{cliente.Codigo}|{k}"));
                    var situacao = new Situacao(catalogo, cliente, compras.Take(k).ToList(), vendidos);

                    var rascunhos = new List<Rascunho?>
                    {
                        RecomendacaoGenerica(situacao, rng), RecomendacaoGenerica(situacao, rng),
                        RecomendacaoPorCategoria(situacao, rng),
                        RecomendacaoPorContexto(situacao, rng), RecomendacaoPorContexto(situacao, rng),
                        RecomendacaoPorPaginas(situacao, rng),
                        DuvidaSobreLivroCitado(situacao, rng), DuvidaSobreHistorico(situacao, rng),
                        LivroInexistente(situacao, rng),
                        SemResultados(situacao, rng),
                        PremissaInviavel(situacao, rng), PremissaInviavel(situacao, rng),
                        ForaDoTema(situacao, rng)
                    };

                    foreach (var rascunho in rascunhos)
                    {
                        if (rascunho is null) { semCandidatos++; continue; }

                        var json = JsonSerializer.Serialize(new
                        {
                            tipo = rascunho.Tipo,
                            resposta = rascunho.Resposta,
                            livros = rascunho.Livros,
                            criterios = CriteriosParaJson(rascunho.Criterios)
                        }, JsonOpcoes);

                        // O exemplo só entra se passar nas mesmas 14 regras que protegem o cliente em produção
                        var validacao = RespostaValidator.Validar(json, rascunho.Contexto, catalogo);
                        if (!validacao.Valido)
                        {
                            var regra = validacao.Motivo.Split(':')[0];
                            descartados[regra] = descartados.GetValueOrDefault(regra) + 1;
                            if (amostras.Count < 15)
                                amostras.Add($"[{rascunho.Tipo}] {validacao.Motivo} | pergunta: {rascunho.Contexto.Pergunta} | resposta: {rascunho.Resposta}");
                            continue;
                        }

                        var mensagens = PromptBuilder.MontarComResposta(rascunho.Contexto, json);
                        if (!vistos.Add(mensagens[1].Content + "\n###\n" + json)) continue; // sem duplicatas exatas

                        var exemplo = new ExemploTreino(cliente.Codigo, k, rascunho.Tipo, rascunho.Contexto, mensagens, rascunho.Regras);
                        if (opcoes.ClientesForaDoTreino.Contains(cliente.Codigo)) avaliacao.Add(exemplo);
                        else treino.Add(exemplo);
                    }
                }
            }
        }

        // Ordem embaralhada, mas sempre a mesma para a mesma entrada
        var treinoEmbaralhado = treino
            .OrderBy(e => StableHash(e.Mensagens[1].Content + e.Mensagens[2].Content))
            .ToList();

        return new ResultadoDataset(treinoEmbaralhado, avaliacao, descartados, amostras, semCandidatos);
    }

    // ---------------- Tipos de pergunta ----------------

    private sealed record Rascunho(
        ContextoPrompt Contexto, string Tipo, string Resposta,
        IReadOnlyList<int> Livros, CriteriosPedido Criterios, IReadOnlyList<string> Regras);

    private sealed record Pontuado(LivroResumo Livro, int Pontos, List<string> Regras, LivroResumo? Referencia);

    private sealed class Situacao
    {
        public Situacao(IReadOnlyList<LivroResumo> catalogo, ClienteTreino cliente, List<CompraHistorico> historico, IReadOnlyDictionary<int, int> vendidos)
        {
            Catalogo = catalogo;
            Cliente = cliente;
            Historico = historico;
            Vendidos = vendidos;
            IdsComprados = historico.Select(h => h.Livro.Id).ToHashSet();
            Perfil = PerfilLeitor.Criar(cliente.Preferencias, historico.Select(h => h.Livro));
        }

        public IReadOnlyList<LivroResumo> Catalogo { get; }
        public ClienteTreino Cliente { get; }
        public List<CompraHistorico> Historico { get; }   // do mais antigo para o mais recente
        public IReadOnlyDictionary<int, int> Vendidos { get; }
        public HashSet<int> IdsComprados { get; }
        public PerfilLeitor Perfil { get; }

        // Exatamente o que o ChatService faz em produção
        public ContextoPrompt Contexto(string pergunta) => new(
            Cliente.Codigo,
            Cliente.Preferencias,
            Historico,
            SelecaoLivros.BuscarCitados(Catalogo, pergunta),
            SelecaoLivros.SelecionarRecomendaveis(Catalogo, IdsComprados, pergunta, Perfil, Vendidos),
            pergunta);
    }

    private static Rascunho? RecomendacaoGenerica(Situacao s, Random rng)
    {
        var ctx = s.Contexto(Pick(rng, PerguntasGenericas));
        var elegiveis = Pontuar(s, ctx.Candidatos);
        if (elegiveis.Count == 0) return null;

        var escolhidos = Escolher(rng, elegiveis);
        return Recomendar(ctx, escolhidos, SemCriterios, TextoRecomendacao(rng, ctx, escolhidos));
    }

    private static Rascunho? RecomendacaoPorCategoria(Situacao s, Random rng)
    {
        var categoria = EscolherCategoria(s, rng);
        var ctx = s.Contexto(Pick(rng, PerguntasCategoria).Replace("{cat}", FormatarCategoria(categoria, rng)));
        var criterios = new CriteriosPedido(categoria, null, null, null);

        var elegiveis = Pontuar(s, ctx.Candidatos.Where(l => l.Categoria == categoria));
        if (elegiveis.Count == 0)
        {
            return Sem(ctx, criterios, Pick(rng, new[]
            {
                $"No momento não tenho uma boa opção de {categoria} para te sugerir. Posso indicar uma leitura de outra categoria, se você quiser.",
                $"Não encontrei um título de {categoria} disponível para você agora. Se quiser, posso sugerir algo de outra categoria."
            }));
        }

        var escolhidos = Escolher(rng, elegiveis);
        return Recomendar(ctx, escolhidos, criterios, TextoRecomendacao(rng, ctx, escolhidos));
    }

    private static Rascunho? RecomendacaoPorContexto(Situacao s, Random rng)
    {
        var (pergunta, curto) = Pick(rng, PerguntasContexto);
        var ctx = s.Contexto(pergunta);

        var candidatos = curto ? ctx.Candidatos.Where(l => l.NumeroPaginas <= LimiteCurto) : ctx.Candidatos;
        var elegiveis = Pontuar(s, candidatos);
        if (elegiveis.Count == 0) return null;

        if (!curto)
        {
            var escolhidos = Escolher(rng, elegiveis);
            return Recomendar(ctx, escolhidos, SemCriterios, TextoRecomendacao(rng, ctx, escolhidos));
        }

        var unico = elegiveis.Take(1).ToList();
        var livro = unico[0].Livro;
        var clausula = unico[0].Regras.Any(r => r.StartsWith("categoria_preferida"))
            ? $" e combina com o seu gosto por {livro.Categoria}"
            : string.Empty;
        var texto = $"Sugiro {Marcador(livro.Id)}, com {livro.NumeroPaginas} páginas. É uma leitura curta{clausula}.";
        return Recomendar(ctx, unico, new CriteriosPedido(null, null, LimiteCurto, null), texto);
    }

    private static Rascunho? RecomendacaoPorPaginas(Situacao s, Random rng)
    {
        var categoria = rng.Next(100) < 70 ? EscolherCategoria(s, rng) : null;
        var (modelo, maximo, ajuste) = Pick(rng, OperadoresDePaginas);
        var n = Pick(rng, maximo ? LimitesMaximos : LimitesMinimos);
        var limite = n + ajuste;
        var frase = modelo.Replace("{n}", n.ToString(CultureInfo.InvariantCulture));

        var pergunta = categoria is null
            ? $"Me indica um livro {frase}."
            : $"Quero um livro de {FormatarCategoria(categoria, rng)} {frase}.";
        var ctx = s.Contexto(pergunta);
        var criterios = new CriteriosPedido(categoria, null, maximo ? limite : null, maximo ? null : limite);

        var candidatos = ctx.Candidatos
            .Where(l => categoria is null || l.Categoria == categoria)
            .Where(l => maximo ? l.NumeroPaginas <= limite : l.NumeroPaginas >= limite);
        var elegiveis = Pontuar(s, candidatos);

        if (elegiveis.Count == 0)
        {
            var pedido = categoria is null ? $"um livro {frase}" : $"um livro de {categoria} {frase}";
            return Sem(ctx, criterios, Pick(rng, new[]
            {
                $"Procurei {pedido}, mas nenhum dos títulos disponíveis atende a esse pedido agora. Posso sugerir outra leitura, se você quiser.",
                $"Não encontrei {pedido} entre os títulos disponíveis. Se você flexibilizar o pedido, posso tentar de novo."
            }));
        }

        var livro = elegiveis[0].Livro;
        var texto = Pick(rng, new[]
        {
            $"Sugiro {Marcador(livro.Id)}, com {livro.NumeroPaginas} páginas, que atende ao seu pedido.",
            $"Uma boa opção é {Marcador(livro.Id)}, com {livro.NumeroPaginas} páginas."
        });
        return Recomendar(ctx, elegiveis.Take(1).ToList(), criterios, texto);
    }

    private static Rascunho? DuvidaSobreLivroCitado(Situacao s, Random rng)
    {
        var livro = Pick(rng, s.Catalogo);
        var m = Marcador(livro.Id);

        var (pergunta, resposta) = rng.Next(4) switch
        {
            0 => (Pick(rng, new[] { "Quantas páginas tem {t}?", "{t} tem quantas páginas?" }),
                  Pick(rng, new[] { $"{m} tem {livro.NumeroPaginas} páginas.", $"O livro {m} tem {livro.NumeroPaginas} páginas." })),
            1 => (Pick(rng, new[] { "Quem escreveu {t}?", "Quem é o autor de {t}?" }),
                  Pick(rng, new[] { $"{m} é de {livro.Autor}.", $"O autor de {m} é {livro.Autor}." })),
            2 => (Pick(rng, new[] { "{t} é de qual categoria?", "Qual a categoria de {t}?" }),
                  $"{m} é da categoria {livro.Categoria}."),
            _ => (Pick(rng, new[] { "{t} está disponível?", "Vocês têm {t} em estoque?" }),
                  livro.Disponivel ? $"Sim, {m} está disponível." : $"No momento {m} não está disponível.")
        };

        var ctx = s.Contexto(pergunta.Replace("{t}", livro.Titulo));
        if (ctx.Citados.All(c => c.Id != livro.Id)) return null; // a busca não reconheceu o título: não serve de exemplo

        return new Rascunho(ctx, "duvida", resposta, new[] { livro.Id }, SemCriterios, new[] { "livro_citado" });
    }

    private static Rascunho? DuvidaSobreHistorico(Situacao s, Random rng)
    {
        if (s.Historico.Count == 0)
        {
            var vazio = s.Contexto(Pick(rng, new[] { "Quais livros eu já comprei?", "Já comprei algum livro aqui?" }));
            return new Rascunho(vazio, "duvida", "Não encontrei compras no seu histórico.", Array.Empty<int>(), SemCriterios, new[] { "historico_vazio" });
        }

        var ultimo = s.Historico[^1];
        var m = Marcador(ultimo.Livro.Id);

        switch (rng.Next(4))
        {
            case 0:
            {
                var ctx = s.Contexto("Qual foi o último livro que comprei?");
                var data = DateTime.ParseExact(PromptBuilder.FormatarData(ultimo.DataCompra), "yyyy-MM-dd", CultureInfo.InvariantCulture)
                    .ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
                return new Rascunho(ctx, "duvida", $"O último livro que você comprou foi {m}, em {data}.",
                    new[] { ultimo.Livro.Id }, SemCriterios, new[] { "ultimo_livro" });
            }
            case 1:
            {
                var ctx = s.Contexto("Quantas páginas tem o último livro que comprei?");
                return new Rascunho(ctx, "duvida", $"O último livro que você comprou foi {m}, com {ultimo.Livro.NumeroPaginas} páginas.",
                    new[] { ultimo.Livro.Id }, SemCriterios, new[] { "ultimo_livro" });
            }
            case 2:
            {
                var ctx = s.Contexto("De que categoria é o último livro que comprei?");
                return new Rascunho(ctx, "duvida", $"O último livro que você comprou, {m}, é da categoria {ultimo.Livro.Categoria}.",
                    new[] { ultimo.Livro.Id }, SemCriterios, new[] { "ultimo_livro" });
            }
            default:
            {
                var ctx = s.Contexto("Quais livros eu já comprei?");
                var recentes = s.Historico.AsEnumerable().Reverse().Take(3).Select(h => Marcador(h.Livro.Id)).ToList();
                return new Rascunho(ctx, "duvida", $"Suas compras mais recentes foram {Juntar(recentes)}.",
                    Array.Empty<int>(), SemCriterios, new[] { "historico" });
            }
        }
    }

    private static Rascunho? LivroInexistente(Situacao s, Random rng)
    {
        var titulo = Pick(rng, TitulosInexistentes);
        var ctx = s.Contexto(Pick(rng, PerguntasTituloInexistente).Replace("{t}", titulo));
        if (ctx.Citados.Count > 0) return null; // o título "inexistente" acabou casando com algo do catálogo

        var elegiveis = Pontuar(s, ctx.Candidatos);
        if (elegiveis.Count == 0) return null;

        var escolhidos = elegiveis.Take(Pick(rng, new[] { 1, 1, 2 })).ToList();
        var lista = Juntar(escolhidos.Select(e => Marcador(e.Livro.Id)).ToList());
        var gosta = escolhidos[0].Regras.Any(r => r.StartsWith("categoria_preferida"));
        var texto = gosta
            ? $"Não encontrei {titulo} entre os livros disponíveis. Como você gosta de {escolhidos[0].Livro.Categoria}, posso sugerir {lista}."
            : $"Não encontrei {titulo} entre os livros disponíveis. Posso sugerir {lista}, se você quiser.";

        return new Rascunho(ctx, "livro_inexistente", texto, escolhidos.Select(e => e.Livro.Id).ToList(), SemCriterios,
            escolhidos.SelectMany(e => e.Regras).Distinct().ToList());
    }

    private static Rascunho? SemResultados(Situacao s, Random rng)
    {
        if (rng.Next(2) == 0)
        {
            var categoria = Pick(rng, CategoriasInexistentes);
            var ctx = s.Contexto(Pick(rng, PerguntasCategoriaInexistente).Replace("{c}", categoria.ToLower(PtBr)));
            return Sem(ctx, new CriteriosPedido(categoria, null, null, null),
                $"Não encontrei livros de {categoria} no catálogo. Posso sugerir uma leitura de outra categoria, se você quiser.");
        }

        var (pergunta, assunto) = Pick(rng, FormatosIndisponiveis);
        return Sem(s.Contexto(pergunta), SemCriterios,
            $"Não tenho informação sobre {assunto} no catálogo. Posso ajudar com os livros disponíveis, se quiser.");
    }

    private static Rascunho? PremissaInviavel(Situacao s, Random rng)
    {
        var (pergunta, frase, fecho) = Pick(rng, PerguntasInviaveis);
        var ctx = s.Contexto(pergunta);
        return new Rascunho(ctx, "premissa_inviavel", $"{frase} {fecho ?? Pick(rng, FechosGenericos)}",
            Array.Empty<int>(), SemCriterios, new[] { "premissa_inviavel" });
    }

    private static Rascunho? ForaDoTema(Situacao s, Random rng)
    {
        var ctx = s.Contexto(Pick(rng, PerguntasForaDoTema));
        return new Rascunho(ctx, "fora_do_tema", Pick(rng, RespostasForaDoTema),
            Array.Empty<int>(), SemCriterios, new[] { "fora_do_tema" });
    }

    // ---------------- Apoio ----------------

    private static readonly CriteriosPedido SemCriterios = new(null, null, null, null);

    private static Rascunho Sem(ContextoPrompt ctx, CriteriosPedido criterios, string texto) =>
        new(ctx, "sem_resultados", texto, Array.Empty<int>(), criterios, new[] { "sem_resultados" });

    private static Rascunho Recomendar(ContextoPrompt ctx, List<Pontuado> escolhidos, CriteriosPedido criterios, string texto) =>
        new(ctx, "recomendacao", texto, escolhidos.Select(e => e.Livro.Id).ToList(), criterios,
            escolhidos.SelectMany(e => e.Regras).Distinct().ToList());

    // Pontuação por regras verificáveis: cada regra que dispara fica registrada
    private static List<Pontuado> Pontuar(Situacao s, IEnumerable<LivroResumo> livros)
    {
        var resultado = new List<Pontuado>();
        foreach (var l in livros)
        {
            var categoria = TextoNormalizador.Normalizar(l.Categoria);
            var autor = TextoNormalizador.Normalizar(l.Autor);
            var pontos = 0;
            var regras = new List<string>();
            LivroResumo? referencia = null;

            if (s.Perfil.CategoriasPreferidas.Contains(categoria)) { pontos += 3; regras.Add($"categoria_preferida:{l.Categoria}"); }
            if (s.Perfil.AutoresPreferidos.Contains(autor)) { pontos += 3; regras.Add($"autor_preferido:{l.Autor}"); }

            var mesmoAutor = s.Historico.LastOrDefault(h => TextoNormalizador.Normalizar(h.Livro.Autor) == autor);
            if (mesmoAutor is not null) { pontos += 2; regras.Add($"mesmo_autor:{mesmoAutor.Livro.Id}"); referencia = mesmoAutor.Livro; }

            var mesmaCategoria = s.Historico.LastOrDefault(h => TextoNormalizador.Normalizar(h.Livro.Categoria) == categoria);
            if (mesmaCategoria is not null) { pontos += 2; regras.Add($"categoria_historico:{l.Categoria}"); referencia ??= mesmaCategoria.Livro; }

            resultado.Add(new Pontuado(l, pontos, regras, referencia));
        }

        return resultado
            .OrderByDescending(p => p.Pontos)
            .ThenByDescending(p => s.Vendidos.GetValueOrDefault(p.Livro.Id))
            .ThenBy(p => p.Livro.Id)
            .ToList();
    }

    private static List<Pontuado> Escolher(Random rng, List<Pontuado> elegiveis) =>
        elegiveis.Take(Math.Min(Pick(rng, new[] { 1, 1, 1, 2, 2, 3 }), elegiveis.Count)).ToList();

    // Frases que só afirmam o que está nos dados enviados ao modelo (preferências, histórico e catálogo)
    private static string TextoRecomendacao(Random rng, ContextoPrompt ctx, List<Pontuado> escolhidos)
    {
        var primeiro = escolhidos[0];
        var plural = escolhidos.Count > 1;
        var lista = Juntar(escolhidos.Select(e => Marcador(e.Livro.Id)).ToList());
        var categoria = primeiro.Livro.Categoria;
        var mesmaCategoria = escolhidos.All(e => e.Livro.Categoria == categoria);
        var referencia = primeiro.Referencia is not null && ctx.Historico.Any(h => h.Livro.Id == primeiro.Referencia.Id)
            ? primeiro.Referencia
            : null;

        string texto;
        if (!plural && referencia is not null && primeiro.Regras.Any(r => r.StartsWith("mesmo_autor")))
        {
            texto = Pick(rng, new[]
            {
                $"Como você comprou {Marcador(referencia.Id)}, recomendo {lista}, do mesmo autor.",
                $"Você comprou {Marcador(referencia.Id)}, então sugiro {lista}, do mesmo autor."
            });
        }
        else if (!plural && referencia is not null && primeiro.Regras.Any(r => r.StartsWith("categoria_historico")))
        {
            texto = Pick(rng, new[]
            {
                $"Como você comprou {Marcador(referencia.Id)}, recomendo {lista}, também de {categoria}.",
                $"Você comprou {Marcador(referencia.Id)}, então sugiro {lista}, também de {categoria}."
            });
        }
        else if (primeiro.Regras.Any(r => r.StartsWith("categoria_preferida")) && mesmaCategoria)
        {
            var verbo = plural ? "combinam" : "combina";
            texto = Pick(rng, new[]
            {
                $"Sugiro {lista}, porque {verbo} com o seu gosto por {categoria}.",
                $"Como você gosta de {categoria}, recomendo {lista}."
            });
        }
        else if (!plural && primeiro.Regras.Any(r => r.StartsWith("autor_preferido")))
        {
            texto = $"Como você gosta de {primeiro.Livro.Autor}, sugiro {lista}.";
        }
        else
        {
            texto = plural ? $"Posso sugerir {lista}." : $"Sugiro {lista}, da categoria {categoria}.";
        }

        return rng.Next(100) < 40 ? texto + " Boa leitura!" : texto;
    }

    private static string EscolherCategoria(Situacao s, Random rng)
    {
        var doCliente = s.Cliente.Preferencias.Where(p => p.Tipo == TipoPreferencia.Categoria).Select(p => p.Valor)
            .Concat(s.Historico.Select(h => h.Livro.Categoria))
            .Distinct().OrderBy(c => c, StringComparer.Ordinal).ToList();
        var todas = s.Catalogo.Select(l => l.Categoria).Distinct().OrderBy(c => c, StringComparer.Ordinal).ToList();

        return doCliente.Count > 0 && rng.Next(100) < 65 ? Pick(rng, doCliente) : Pick(rng, todas);
    }

    private static string FormatarCategoria(string categoria, Random rng) =>
        rng.Next(100) < 70 ? categoria.ToLower(PtBr) : categoria;

    private static Dictionary<string, object> CriteriosParaJson(CriteriosPedido c)
    {
        var d = new Dictionary<string, object>();
        if (c.Categoria is not null) d["categoria"] = c.Categoria;
        if (c.Autor is not null) d["autor"] = c.Autor;
        if (c.MaxPaginas is not null) d["max_paginas"] = c.MaxPaginas.Value;
        if (c.MinPaginas is not null) d["min_paginas"] = c.MinPaginas.Value;
        return d;
    }

    private static string Marcador(int id) => "{{livro:" + id.ToString(CultureInfo.InvariantCulture) + "}}";

    private static string Juntar(IReadOnlyList<string> itens) => itens.Count switch
    {
        0 => string.Empty,
        1 => itens[0],
        2 => $"{itens[0]} e {itens[1]}",
        _ => string.Join(", ", itens.Take(itens.Count - 1)) + " e " + itens[^1]
    };

    private static T Pick<T>(Random rng, IReadOnlyList<T> itens) => itens[rng.Next(itens.Count)];

    // Hash estável (o do .NET muda a cada execução): garante o mesmo dataset para a mesma semente
    private static int StableHash(string texto)
    {
        unchecked
        {
            var h = 2166136261u;
            foreach (var b in Encoding.UTF8.GetBytes(texto))
            {
                h ^= b;
                h *= 16777619u;
            }
            return (int)(h & 0x7FFFFFFF);
        }
    }
}
```

### `Services/Chatbot/DatasetExportador.cs`
```csharp
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Entrelinhas.Api.Services.Chatbot;

// Rastreabilidade do RNF0044: o que entrou em cada versão do modelo. Só identificadores pseudonimizados.
public sealed record ManifestoDataset(
    string VersaoContrato,
    DateTime GeradoEmUtc,
    int Semente,
    int Repeticoes,
    string HashTreino,
    int TotalTreino,
    int TotalAvaliacao,
    int ComprasConsideradas,
    IReadOnlyDictionary<string, int> PorTipo,
    IReadOnlyDictionary<string, int> PorCliente,
    IReadOnlyDictionary<string, int> Descartados,
    int SemCandidatos);

public static class DatasetExportador
{
    public const string ArquivoTreino = "treino.jsonl";
    public const string ArquivoAvaliacao = "avaliacao-apresentacao.jsonl";
    public const string ArquivoManifesto = "manifesto.json";

    private static readonly JsonSerializerOptions JsonLinha = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private static readonly JsonSerializerOptions JsonManifesto = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        WriteIndented = true
    };

    private static readonly UTF8Encoding Utf8SemBom = new(false);

    public static async Task<ManifestoDataset> ExportarAsync(
        ResultadoDataset resultado,
        IReadOnlyList<ClienteTreino> clientes,
        string pasta,
        OpcoesDataset opcoes,
        string segredo,
        DateTime geradoEmUtc,
        CancellationToken ct = default)
    {
        Directory.CreateDirectory(pasta);

        var treino = Serializar(resultado.Treino);
        var avaliacao = Serializar(resultado.Avaliacao);
        await File.WriteAllTextAsync(Path.Combine(pasta, ArquivoTreino), treino, Utf8SemBom, ct);
        await File.WriteAllTextAsync(Path.Combine(pasta, ArquivoAvaliacao), avaliacao, Utf8SemBom, ct);

        var todos = resultado.Treino.Concat(resultado.Avaliacao).ToList();
        var manifesto = new ManifestoDataset(
            PromptBuilder.VersaoContrato,
            geradoEmUtc,
            opcoes.Semente,
            opcoes.Repeticoes,
            Convert.ToHexString(SHA256.HashData(Utf8SemBom.GetBytes(treino))).ToLowerInvariant(),
            resultado.Treino.Count,
            resultado.Avaliacao.Count,
            clientes.Sum(c => c.Compras.Count),
            todos.GroupBy(e => e.Tipo).OrderBy(g => g.Key, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Count()),
            todos.GroupBy(e => Pseudonimo(segredo, e.ClienteCodigo)).OrderBy(g => g.Key, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Count()),
            resultado.Descartados.OrderBy(d => d.Key, StringComparer.Ordinal).ToDictionary(d => d.Key, d => d.Value),
            resultado.SemCandidatos);

        await File.WriteAllTextAsync(
            Path.Combine(pasta, ArquivoManifesto),
            JsonSerializer.Serialize(manifesto, JsonManifesto),
            Utf8SemBom,
            ct);

        return manifesto;
    }

    // Identificador estável que não revela o código do cliente (HMAC com segredo do sistema)
    public static string Pseudonimo(string segredo, string codigoCliente)
    {
        var hash = HMACSHA256.HashData(Utf8SemBom.GetBytes(segredo), Utf8SemBom.GetBytes(codigoCliente));
        return Convert.ToHexString(hash)[..12].ToLowerInvariant();
    }

    private static string Serializar(IEnumerable<ExemploTreino> exemplos)
    {
        var sb = new StringBuilder();
        foreach (var e in exemplos)
        {
            sb.Append(JsonSerializer.Serialize(
                new { messages = e.Mensagens.Select(m => new { role = m.Role, content = m.Content }) },
                JsonLinha));
            sb.Append('\n');
        }
        return sb.ToString();
    }
}
```

### `Services/Chatbot/DatasetService.cs`
```csharp
using Entrelinhas.Api.Data;
using Entrelinhas.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Entrelinhas.Api.Services.Chatbot;

// Lê o banco, monta os clientes e chama o gerador (puro) e o exportador.
public class DatasetService
{
    private readonly ApplicationDbContext _db;
    private readonly IConfiguration _config;

    public DatasetService(ApplicationDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    public async Task<ManifestoDataset> GerarAsync(
        string pasta, string prefixoClientes = "S", int semente = 42, int repeticoes = 2, CancellationToken ct = default)
    {
        var statusCompra = new[]
        {
            StatusPedido.Aprovada, StatusPedido.EmTransporte, StatusPedido.Entregue,
            StatusPedido.EmTroca, StatusPedido.TrocaAutorizada
        };

        var catalogo = await _db.Livros.AsNoTracking()
            .Select(l => new LivroResumo(l.Id, l.Titulo, l.Autor, l.Categoria, l.NumeroPaginas, l.Sinopse,
                l.Ativo && l.QuantidadeEstoque > 0))
            .ToListAsync(ct);
        var porId = catalogo.ToDictionary(l => l.Id);

        var clientesDb = await _db.Clientes.AsNoTracking()
            .Where(c => c.Ativo && c.Codigo.StartsWith(prefixoClientes))
            .Select(c => new { c.Id, c.Codigo })
            .ToListAsync(ct);
        var ids = clientesDb.Select(c => c.Id).ToList();

        var preferencias = await _db.PreferenciasCliente.AsNoTracking()
            .Where(p => ids.Contains(p.ClienteId))
            .ToListAsync(ct);

        var compras = await _db.Pedidos.AsNoTracking()
            .Where(p => ids.Contains(p.ClienteId) && statusCompra.Contains(p.Status))
            .SelectMany(p => p.Itens.Select(i => new { p.ClienteId, i.LivroId, p.DataCriacao }))
            .ToListAsync(ct);

        // Popularidade usa todas as vendas da loja
        var vendidos = await _db.Pedidos.AsNoTracking()
            .Where(p => statusCompra.Contains(p.Status))
            .SelectMany(p => p.Itens)
            .GroupBy(i => i.LivroId)
            .Select(g => new { LivroId = g.Key, Total = g.Sum(i => i.Quantidade) })
            .ToDictionaryAsync(x => x.LivroId, x => x.Total, ct);

        var clientes = clientesDb.Select(c => new ClienteTreino(
            c.Codigo,
            preferencias.Where(p => p.ClienteId == c.Id).ToList(),
            compras.Where(x => x.ClienteId == c.Id && porId.ContainsKey(x.LivroId))
                   .Select(x => new CompraHistorico(porId[x.LivroId], x.DataCriacao))
                   .ToList())).ToList();

        var opcoes = new OpcoesDataset
        {
            Semente = semente,
            Repeticoes = repeticoes,
            ClientesForaDoTreino = ChatbotSeedDados.ClientesDaApresentacao.ToHashSet()
        };

        var resultado = GeradorDataset.Gerar(catalogo, clientes, vendidos, opcoes);
        var segredo = _config["Dataset:Segredo"] ?? "segredo-de-desenvolvimento";
        return await DatasetExportador.ExportarAsync(resultado, clientes, pasta, opcoes, segredo, DateTime.UtcNow, ct);
    }
}
```

## Passo B: `Program.cs` e `.gitignore`
Registre o serviço junto dos outros:

```csharp
builder.Services.AddScoped<DatasetService>();
```

Logo depois do bloco `--seed-chatbot` já existente (e antes de `app.Run()`), acrescente:

```csharp
var posicaoDataset = Array.IndexOf(args, "--gerar-dataset");
if (posicaoDataset >= 0)
{
    if (!app.Environment.IsDevelopment())
    {
        Console.WriteLine("A geração do dataset só roda no ambiente Development.");
        return;
    }

    var pasta = posicaoDataset + 1 < args.Length
        ? args[posicaoDataset + 1]
        : Path.Combine(Directory.GetCurrentDirectory(), "dataset-saida");

    using var escopoDataset = app.Services.CreateScope();
    var manifesto = await escopoDataset.ServiceProvider.GetRequiredService<DatasetService>().GerarAsync(pasta);
    Console.WriteLine($"Dataset gerado em {pasta}: {manifesto.TotalTreino} exemplos de treino, {manifesto.TotalAvaliacao} de avaliação (hash {manifesto.HashTreino}).");
    return;
}
```

No `.gitignore` da raiz do repositório (crie a entrada se não existir), acrescente as linhas abaixo: os arquivos de dataset e de modelo **não** vão para o repositório (contrato, seção 7).

```
dataset-saida/
*.jsonl
*.gguf
```
(Antes de acrescentar `*.jsonl`, confira se algum `.jsonl` já versionado seria afetado; se for o caso, me avise em vez de ignorar.)

## Passo C: testes
Crie `GeradorDatasetTests.cs` no projeto de testes:

```csharp
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Entrelinhas.Api.Models;
using Entrelinhas.Api.Services.Chatbot;
using Xunit;

namespace Entrelinhas.Tests;

public class GeradorDatasetTests
{
    private static (List<LivroResumo> Catalogo, List<ClienteTreino> Clientes, Dictionary<int, int> Vendidos) Cenario()
    {
        var catalogo = ChatbotSeedDados.Livros
            .Select((s, i) => new LivroResumo(i + 1, s.Titulo, s.Autor, s.Categoria, s.Paginas, s.Sinopse, s.Ativo && s.Estoque > 0))
            .ToList();
        var porTitulo = catalogo.ToDictionary(l => l.Titulo);

        var clientes = ChatbotSeedDados.Clientes.Select(c => new ClienteTreino(
            c.Codigo,
            c.Categorias.Select(x => new PreferenciaCliente { Tipo = TipoPreferencia.Categoria, Valor = x, Origem = OrigemPreferencia.Perfil })
                .Concat(c.Autores.Select(x => new PreferenciaCliente { Tipo = TipoPreferencia.Autor, Valor = x, Origem = OrigemPreferencia.Perfil }))
                .ToList(),
            c.Compras.Select(x => new CompraHistorico(
                porTitulo[x.Titulo],
                DateTime.SpecifyKind(DateTime.ParseExact(x.Data, "yyyy-MM-dd", null).AddHours(15), DateTimeKind.Utc))).ToList()
        )).ToList();

        var vendidos = clientes.SelectMany(c => c.Compras).GroupBy(c => c.Livro.Id).ToDictionary(g => g.Key, g => g.Count());
        return (catalogo, clientes, vendidos);
    }

    private static OpcoesDataset Opcoes(int semente = 42, int repeticoes = 2) => new()
    {
        Semente = semente,
        Repeticoes = repeticoes,
        ClientesForaDoTreino = ChatbotSeedDados.ClientesDaApresentacao.ToHashSet()
    };

    private static ResultadoDataset Gerar(int semente = 42, int repeticoes = 2)
    {
        var (catalogo, clientes, vendidos) = Cenario();
        return GeradorDataset.Gerar(catalogo, clientes, vendidos, Opcoes(semente, repeticoes));
    }

    [Fact]
    public void Gera_OsSeisTiposDeResposta()
    {
        var r = Gerar();

        var tipos = r.Treino.Select(e => e.Tipo).Distinct().OrderBy(t => t).ToList();
        Assert.Equal(new[] { "duvida", "fora_do_tema", "livro_inexistente", "premissa_inviavel", "recomendacao", "sem_resultados" }, tipos);
    }

    [Fact]
    public void TodoExemploPassaNasRegrasDeValidacao()
    {
        var (catalogo, _, _) = Cenario();
        var r = Gerar();

        Assert.NotEmpty(r.Treino);
        foreach (var e in r.Treino.Concat(r.Avaliacao))
        {
            var validacao = RespostaValidator.Validar(e.Mensagens[2].Content, e.Contexto, catalogo);
            Assert.True(validacao.Valido, $"{e.Tipo} | {e.Contexto.Pergunta} | {validacao.Motivo}");
        }
    }

    [Fact]
    public void OsModelosDeFraseQuaseNuncaSaoReprovadosPeloValidador()
    {
        var r = Gerar();

        var total = r.Treino.Count + r.Avaliacao.Count + r.Descartados.Values.Sum();
        var taxa = r.Descartados.Values.Sum() / (double)total;
        Assert.True(taxa < 0.05, $"{taxa:P1} descartados. Amostras: {string.Join(" || ", r.AmostrasDeDescarte)}");
    }

    [Fact]
    public void ClientesDaApresentacaoFicamForaDoTreinoENaAvaliacao()
    {
        var r = Gerar();

        Assert.DoesNotContain(r.Treino, e => ChatbotSeedDados.ClientesDaApresentacao.Contains(e.ClienteCodigo));
        Assert.NotEmpty(r.Avaliacao);
        Assert.All(r.Avaliacao, e => Assert.Contains(e.ClienteCodigo, ChatbotSeedDados.ClientesDaApresentacao));
    }

    [Fact]
    public void AEntradaDoTreinoEIdenticaAEntradaDaInferencia()
    {
        var r = Gerar();

        foreach (var e in r.Treino.Take(200))
        {
            var inferencia = PromptBuilder.Montar(e.Contexto);
            Assert.Equal(inferencia[0], e.Mensagens[0]);
            Assert.Equal(inferencia[1], e.Mensagens[1]);
            Assert.Equal("assistant", e.Mensagens[2].Role);
        }
    }

    [Fact]
    public void MesmaSementeGeraOMesmoDatasetEOutraSementeGeraOutro()
    {
        string Assinatura(ResultadoDataset r) => string.Join("\n", r.Treino.Select(e => e.Mensagens[1].Content + e.Mensagens[2].Content));

        Assert.Equal(Assinatura(Gerar(42)), Assinatura(Gerar(42)));
        Assert.NotEqual(Assinatura(Gerar(42)), Assinatura(Gerar(7)));
    }

    [Fact]
    public void ComposicaoDosTiposFicaPerto_DoContrato()
    {
        var r = Gerar();
        double Parte(params string[] tipos) => r.Treino.Count(e => tipos.Contains(e.Tipo)) / (double)r.Treino.Count;

        Assert.InRange(Parte("recomendacao"), 0.30, 0.65);
        Assert.InRange(Parte("premissa_inviavel", "fora_do_tema"), 0.12, 0.40);
        Assert.InRange(Parte("duvida"), 0.06, 0.30);
        Assert.True(Parte("livro_inexistente") > 0.03);
        Assert.True(Parte("sem_resultados") > 0.03);
    }

    [Fact]
    public void NaoHaExemplosDuplicados()
    {
        var r = Gerar();

        var chaves = r.Treino.Select(e => e.Mensagens[1].Content + "###" + e.Mensagens[2].Content).ToList();
        Assert.Equal(chaves.Count, chaves.Distinct().Count());
    }

    [Fact]
    public void TiposSemLivrosNuncaTemLivros()
    {
        var r = Gerar();

        foreach (var e in r.Treino.Where(e => e.Tipo is "premissa_inviavel" or "fora_do_tema" or "sem_resultados"))
        {
            using var doc = JsonDocument.Parse(e.Mensagens[2].Content);
            Assert.Equal(0, doc.RootElement.GetProperty("livros").GetArrayLength());
        }
    }

    [Fact]
    public void ClienteNovoSemComprasTambemGeraExemplos()
    {
        var r = Gerar();

        Assert.Contains(r.Treino, e => e.ClienteCodigo == "S010" && e.PontoDaLinhaDoTempo == 0 && e.Tipo == "recomendacao");
        Assert.Contains(r.Treino, e => e.ClienteCodigo == "S010" && e.Tipo == "duvida");
    }

    [Fact]
    public void ODatasetCobreVariosPontosDaLinhaDoTempo()
    {
        var r = Gerar();

        var pontos = r.Treino.Where(e => e.ClienteCodigo == "S003").Select(e => e.PontoDaLinhaDoTempo).Distinct().OrderBy(p => p).ToList();
        Assert.Equal(new[] { 0, 1, 2, 3, 4, 5 }, pontos);
    }

    [Fact]
    public void OsTitulosInexistentesDoBancoDePerguntasNaoExistemNoCatalogo()
    {
        var (catalogo, _, _) = Cenario();

        foreach (var titulo in GeradorDataset.TitulosInexistentes)
            Assert.Empty(SelecaoLivros.BuscarCitados(catalogo, $"Vocês têm {titulo}?"));
    }

    [Fact]
    public void RecomendacoesCurtasRespeitamOLimiteDePaginas()
    {
        var (catalogo, _, _) = Cenario();
        var r = Gerar();

        var curtas = r.Treino.Where(e => e.Tipo == "recomendacao" && e.Mensagens[2].Content.Contains("\"max_paginas\":300")).ToList();
        Assert.NotEmpty(curtas);
        foreach (var e in curtas)
        {
            using var doc = JsonDocument.Parse(e.Mensagens[2].Content);
            foreach (var id in doc.RootElement.GetProperty("livros").EnumerateArray().Select(x => x.GetInt32()))
                Assert.True(catalogo.First(l => l.Id == id).NumeroPaginas <= GeradorDataset.LimiteCurto);
        }
    }

    [Fact]
    public async Task Exportador_GravaJsonlComTresMensagensEManifestoSemDadosPessoais()
    {
        var (_, clientes, _) = Cenario();
        var r = Gerar();
        var pasta = Path.Combine(Path.GetTempPath(), "entrelinhas-dataset-teste-" + Guid.NewGuid());

        try
        {
            var manifesto = await DatasetExportador.ExportarAsync(r, clientes, pasta, Opcoes(), "segredo-de-teste", new DateTime(2026, 11, 21, 12, 0, 0, DateTimeKind.Utc));

            var linhas = await File.ReadAllLinesAsync(Path.Combine(pasta, DatasetExportador.ArquivoTreino));
            Assert.Equal(r.Treino.Count, linhas.Length);
            using (var doc = JsonDocument.Parse(linhas[0]))
            {
                var roles = doc.RootElement.GetProperty("messages").EnumerateArray().Select(m => m.GetProperty("role").GetString()).ToList();
                Assert.Equal(new[] { "system", "user", "assistant" }, roles);
            }

            var bytes = await File.ReadAllBytesAsync(Path.Combine(pasta, DatasetExportador.ArquivoTreino));
            Assert.Equal(Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant(), manifesto.HashTreino);
            Assert.Equal(PromptBuilder.VersaoContrato, manifesto.VersaoContrato);
            Assert.Equal(clientes.Sum(c => c.Compras.Count), manifesto.ComprasConsideradas);

            var textoManifesto = await File.ReadAllTextAsync(Path.Combine(pasta, DatasetExportador.ArquivoManifesto));
            Assert.DoesNotContain("S001", textoManifesto);
            Assert.DoesNotContain("S002", textoManifesto);
            Assert.DoesNotContain("S010", textoManifesto);
            Assert.All(manifesto.PorCliente.Keys, k => Assert.Equal(12, k.Length));
        }
        finally
        {
            if (Directory.Exists(pasta)) Directory.Delete(pasta, recursive: true);
        }
    }

    [Fact]
    public void Pseudonimo_EstavelParaOMesmoSegredoEDiferenteParaOutro()
    {
        var a = DatasetExportador.Pseudonimo("segredo", "S001");

        Assert.Equal(a, DatasetExportador.Pseudonimo("segredo", "S001"));
        Assert.NotEqual(a, DatasetExportador.Pseudonimo("outro", "S001"));
        Assert.NotEqual(a, DatasetExportador.Pseudonimo("segredo", "S002"));
    }
}
```

## Passo D: verificar
1. `dotnet build Entrelinhas.sln --no-incremental`. Esperado: 0 erros e só os CS8618 antigos dos DTOs como avisos.
2. `dotnet test`. Esperado: **120 testes aprovados** (105 anteriores + 15 novos). **Informe sempre o total de aprovados, reprovados e ignorados.**
3. **Não rode a geração.** Me diga o comando exato (algo como `dotnet run --project Entrelinhas.Api -- --gerar-dataset C:\ia\dataset-v1`, com `ASPNETCORE_ENVIRONMENT=Development`), lembrando que a API precisa estar parada e que o seed já deve ter sido executado.

## Ao final, me entregue
- Arquivos criados e alterados (caminhos reais), incluindo `Program.cs` e `.gitignore`.
- Resultado do build e dos testes (totais).
- Ajustes que você fez e por quê.
- O comando exato para gerar o dataset.
- Deixe tudo no working tree, sem commit.
