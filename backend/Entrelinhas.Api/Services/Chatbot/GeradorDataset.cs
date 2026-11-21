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

// Os montadores de exemplo do gerador (o mesmo nome dos métodos privados abaixo)
public enum TipoPergunta
{
    RecomendacaoGenerica,
    RecomendacaoPorCategoria,
    RecomendacaoPorContexto,
    RecomendacaoPorPaginas,
    DuvidaSobreLivroCitado,
    DuvidaSobreHistorico,
    LivroInexistente,
    SemResultados,
    PremissaInviavel,
    ForaDoTema
}

// Exemplos difíceis de páginas e quantos foram descartados por sem_resultados falso
public sealed record ResultadoPaginasDificeis(IReadOnlyList<ExemploTreino> Exemplos, int SemResultadosFalso);

// Um exemplo isolado já validado: o contexto exato enviado ao modelo e a resposta JSON
public sealed record ExemploGerado(string Tipo, ContextoPrompt Contexto, string RespostaJson, ResultadoValidacao Validacao);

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

    // ---------------- Frases e critérios (as perguntas ficam em BancoPerguntas) ----------------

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
    public static IReadOnlyList<string> TitulosInexistentes => BancoPerguntas.Padrao.TitulosInexistentes;

    private static readonly string[] FechosGenericos =
    {
        "Se quiser, me diga de que gênero você gosta e eu sugiro uma leitura para outra hora.",
        "Posso indicar uma leitura para um momento mais tranquilo. Que tipo de história você prefere?",
        "Se você me contar do que gosta, eu sugiro uma leitura para outra ocasião."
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
                    var situacao = new Situacao(catalogo, cliente, compras.Take(k).ToList(), vendidos, BancoPerguntas.Padrao, null);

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

                        var json = SerializarResposta(rascunho);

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

    // Um único exemplo, com as mesmas regras e frases do Gerar, para um banco de perguntas escolhido
    // (usado pelo seed de feedback). Devolve null se não houver como montar a resposta ou se ela não
    // passar no RespostaValidator. ajustarPergunta é aplicado antes de montar o contexto (ex.: a máscara
    // de dados pessoais, como no ChatService).
    public static ExemploGerado? Responder(
        TipoPergunta tipo,
        IReadOnlyList<LivroResumo> catalogo,
        ClienteTreino cliente,
        IReadOnlyList<CompraHistorico> historico,
        IReadOnlyDictionary<int, int> vendidos,
        Random rng,
        BancoPerguntas banco,
        Func<string, string>? ajustarPergunta = null)
    {
        var compras = historico.OrderBy(c => c.DataCompra).ThenBy(c => c.Livro.Id).ToList();
        var s = new Situacao(catalogo, cliente, compras, vendidos, banco, ajustarPergunta);

        var rascunho = tipo switch
        {
            TipoPergunta.RecomendacaoGenerica => RecomendacaoGenerica(s, rng),
            TipoPergunta.RecomendacaoPorCategoria => RecomendacaoPorCategoria(s, rng),
            TipoPergunta.RecomendacaoPorContexto => RecomendacaoPorContexto(s, rng),
            TipoPergunta.RecomendacaoPorPaginas => RecomendacaoPorPaginas(s, rng),
            TipoPergunta.DuvidaSobreLivroCitado => DuvidaSobreLivroCitado(s, rng),
            TipoPergunta.DuvidaSobreHistorico => DuvidaSobreHistorico(s, rng),
            TipoPergunta.LivroInexistente => LivroInexistente(s, rng),
            TipoPergunta.SemResultados => SemResultados(s, rng),
            TipoPergunta.PremissaInviavel => PremissaInviavel(s, rng),
            _ => ForaDoTema(s, rng)
        };
        if (rascunho is null) return null;

        var json = SerializarResposta(rascunho);
        var validacao = RespostaValidator.Validar(json, rascunho.Contexto, catalogo);
        return validacao.Valido ? new ExemploGerado(rascunho.Tipo, rascunho.Contexto, json, validacao) : null;
    }

    // Dataset v2 em diante (banco adicional BancoPerguntas.GenerosInexistentes): cada formulação uma vez,
    // no ÚLTIMO ponto da linha do tempo, em rodízio entre os clientes de treino. Mesma regra e mesmo texto
    // do sem_resultados de categoria inexistente do v1 (criterios.categoria preenchido). Só entra o que passa
    // no RespostaValidator.
    public static IReadOnlyList<ExemploTreino> GerarGenerosInexistentes(
        IReadOnlyList<LivroResumo> catalogo,
        IReadOnlyList<ClienteTreino> clientes,
        IReadOnlyDictionary<int, int> vendidos,
        OpcoesDataset opcoes)
    {
        var deTreino = clientes
            .Where(c => !opcoes.ClientesForaDoTreino.Contains(c.Codigo))
            .OrderBy(c => c.Codigo, StringComparer.Ordinal)
            .ToList();
        if (deTreino.Count == 0) return Array.Empty<ExemploTreino>();

        var formulacoes = BancoPerguntas.GenerosInexistentes
            .SelectMany(g => g.Perguntas.Select(p => (g.Genero, Pergunta: p)))
            .ToList();

        var exemplos = new List<ExemploTreino>();
        for (var i = 0; i < formulacoes.Count; i++)
        {
            var (genero, pergunta) = formulacoes[i];
            var cliente = deTreino[i % deTreino.Count];
            var compras = cliente.Compras.OrderBy(c => c.DataCompra).ThenBy(c => c.Livro.Id).ToList();
            var s = new Situacao(catalogo, cliente, compras, vendidos, BancoPerguntas.Padrao, null);

            var rascunho = Sem(s.Contexto(pergunta), new CriteriosPedido(genero, null, null, null), TextoCategoriaInexistente(genero))
                with { Regras = new[] { "genero_inexistente" } };
            var json = SerializarResposta(rascunho);
            if (!RespostaValidator.Validar(json, rascunho.Contexto, catalogo).Valido) continue;

            exemplos.Add(new ExemploTreino(cliente.Codigo, compras.Count, rascunho.Tipo, rascunho.Contexto,
                PromptBuilder.MontarComResposta(rascunho.Contexto, json), rascunho.Regras));
        }
        return exemplos;
    }

    public const int ExploracaoPorCliente = 3;

    // Frases novas e curtas que só afirmam o que está nos dados (sem "mais vendidos", sem categoria)
    private static readonly string[] FrasesExploracao =
    {
        "Posso começar sugerindo {lista}.",
        "Aqui vão algumas opções: {lista}.",
        "Separei três títulos para você: {lista}."
    };

    // Dataset v2 em diante (banco adicional BancoPerguntas.ExploracaoCatalogo): pedidos para conhecer o catálogo,
    // respondidos como recomendacao com os 3 primeiros livros pela mesma pontuação do v1 (Pontuar), criterios {}.
    // 3 formulações por cliente de treino, no último ponto, em rodízio. Só entra o que passa no RespostaValidator.
    public static IReadOnlyList<ExemploTreino> GerarExploracaoCatalogo(
        IReadOnlyList<LivroResumo> catalogo,
        IReadOnlyList<ClienteTreino> clientes,
        IReadOnlyDictionary<int, int> vendidos,
        OpcoesDataset opcoes)
    {
        var deTreino = clientes
            .Where(c => !opcoes.ClientesForaDoTreino.Contains(c.Codigo))
            .OrderBy(c => c.Codigo, StringComparer.Ordinal)
            .ToList();
        var formulacoes = BancoPerguntas.ExploracaoCatalogo;
        var reservadas = BancoPerguntas.PerguntasReservadasAvaliacao.Select(TextoNormalizador.Normalizar).ToHashSet();
        var vistos = new HashSet<string>();
        var exemplos = new List<ExemploTreino>();

        for (var c = 0; c < deTreino.Count; c++)
        {
            var cliente = deTreino[c];
            var rng = new Random(StableHash($"{opcoes.Semente}|exploracao|{cliente.Codigo}"));
            var compras = cliente.Compras.OrderBy(x => x.DataCompra).ThenBy(x => x.Livro.Id).ToList();
            var s = new Situacao(catalogo, cliente, compras, vendidos, BancoPerguntas.Padrao, null);

            for (var j = 0; j < ExploracaoPorCliente; j++)
            {
                var pergunta = formulacoes[(c * ExploracaoPorCliente + j) % formulacoes.Count];
                if (reservadas.Contains(TextoNormalizador.Normalizar(pergunta))) continue;

                var ctx = s.Contexto(pergunta);
                var elegiveis = Pontuar(s, ctx.Candidatos);
                if (elegiveis.Count < 3) continue;

                var escolhidos = elegiveis.Take(3).ToList();
                var texto = Pick(rng, FrasesExploracao).Replace("{lista}", Juntar(escolhidos.Select(e => Marcador(e.Livro.Id)).ToList()));
                var rascunho = Recomendar(ctx, escolhidos, SemCriterios, texto);
                rascunho = rascunho with { Regras = rascunho.Regras.Append("exploracao_catalogo").ToList() };

                var json = SerializarResposta(rascunho);
                if (!RespostaValidator.Validar(json, rascunho.Contexto, catalogo).Valido) continue;

                var mensagens = PromptBuilder.MontarComResposta(rascunho.Contexto, json);
                if (!vistos.Add(DatasetExportador.LinhaTreino(mensagens))) continue;
                exemplos.Add(new ExemploTreino(cliente.Codigo, compras.Count, rascunho.Tipo, rascunho.Contexto, mensagens, rascunho.Regras));
            }
        }
        return exemplos;
    }

    public const int CriteriosNaoSuportadosPorCliente = 3;

    // Dataset v2 em diante (banco adicional BancoPerguntas.CriteriosNaoSuportados): pedidos com um critério que o
    // contrato não filtra. Resposta recomendacao com 1 a 3 livros pela pontuação do v1, criterios {} e um texto que
    // diz que o filtro não existe, sem afirmar que os livros atendem ao pedido e sem repetir números da pergunta.
    // 3 formulações por cliente de treino, no último ponto, em rodízio. Só entra o que passa no RespostaValidator.
    public static IReadOnlyList<ExemploTreino> GerarCriteriosNaoSuportados(
        IReadOnlyList<LivroResumo> catalogo,
        IReadOnlyList<ClienteTreino> clientes,
        IReadOnlyDictionary<int, int> vendidos,
        OpcoesDataset opcoes)
    {
        var deTreino = clientes
            .Where(c => !opcoes.ClientesForaDoTreino.Contains(c.Codigo))
            .OrderBy(c => c.Codigo, StringComparer.Ordinal)
            .ToList();
        var formulacoes = BancoPerguntas.CriteriosNaoSuportados;
        var reservadas = BancoPerguntas.PerguntasReservadasAvaliacao.Select(TextoNormalizador.Normalizar).ToHashSet();
        var vistos = new HashSet<string>();
        var exemplos = new List<ExemploTreino>();

        for (var c = 0; c < deTreino.Count; c++)
        {
            var cliente = deTreino[c];
            var rng = new Random(StableHash($"{opcoes.Semente}|criterios|{cliente.Codigo}"));
            var compras = cliente.Compras.OrderBy(x => x.DataCompra).ThenBy(x => x.Livro.Id).ToList();
            var s = new Situacao(catalogo, cliente, compras, vendidos, BancoPerguntas.Padrao, null);

            for (var j = 0; j < CriteriosNaoSuportadosPorCliente; j++)
            {
                var pergunta = formulacoes[(c * CriteriosNaoSuportadosPorCliente + j) % formulacoes.Count];
                if (reservadas.Contains(TextoNormalizador.Normalizar(pergunta))) continue;

                var ctx = s.Contexto(pergunta);
                var elegiveis = Pontuar(s, ctx.Candidatos);
                if (elegiveis.Count == 0) continue;

                var escolhidos = elegiveis.Take(Math.Min(Pick(rng, new[] { 1, 2, 3 }), elegiveis.Count)).ToList();
                var rascunho = Recomendar(ctx, escolhidos, SemCriterios, TextoCriterioNaoSuportado(rng, escolhidos));
                rascunho = rascunho with { Regras = rascunho.Regras.Append("criterio_nao_suportado").ToList() };

                var json = SerializarResposta(rascunho);
                if (!RespostaValidator.Validar(json, rascunho.Contexto, catalogo).Valido) continue;

                var mensagens = PromptBuilder.MontarComResposta(rascunho.Contexto, json);
                if (!vistos.Add(DatasetExportador.LinhaTreino(mensagens))) continue;
                exemplos.Add(new ExemploTreino(cliente.Codigo, compras.Count, rascunho.Tipo, rascunho.Contexto, mensagens, rascunho.Regras));
            }
        }
        return exemplos;
    }

    // Só afirma que o filtro não existe e quais livros sugere; o "gosto por <categoria>" só aparece quando a
    // categoria do livro é uma preferência do cliente (está nos dados) e há um único livro
    private static string TextoCriterioNaoSuportado(Random rng, List<Pontuado> escolhidos)
    {
        var lista = Juntar(escolhidos.Select(e => Marcador(e.Livro.Id)).ToList());
        var frases = new List<string>
        {
            $"Não tenho esse filtro por aqui, mas posso sugerir {lista}.",
            $"Esse critério eu não consigo aplicar, então sugiro {lista}."
        };
        var unico = escolhidos.Count == 1 ? escolhidos[0] : null;
        if (unico is not null && unico.Regras.Any(r => r.StartsWith("categoria_preferida")))
            frases.Add($"Não consigo filtrar por isso, mas {lista} combina com o seu gosto por {unico.Livro.Categoria}.");
        return Pick(rng, frases);
    }

    public const double MargemDificil = 0.15;
    public const int DificeisPorCliente = 4;

    // Dataset v2 em diante (banco adicional BancoPerguntas.PedidosPorPaginas): pedidos por páginas em que o
    // 1º candidato da categoria preferida passa do limite por pouco (até 15%), no último ponto de cada cliente
    // de treino. A resposta segue as mesmas regras e frases do v1 (filtro, Pontuar e o primeiro), inclusive
    // saindo da categoria preferida quando nada dela cabe. Só entra o que passa no RespostaValidator.
    public static IReadOnlyList<ExemploTreino> GerarPaginasDificeis(
        IReadOnlyList<LivroResumo> catalogo,
        IReadOnlyList<ClienteTreino> clientes,
        IReadOnlyDictionary<int, int> vendidos,
        OpcoesDataset opcoes) =>
        GerarPaginasDificeisComDescartes(catalogo, clientes, vendidos, opcoes).Exemplos;

    // Também conta os descartados: sem_resultados "falso" = a resposta diria que nada atende, mas o catálogo ativo
    // (com estoque) tem um livro que atende o limite. Acontece porque a resposta olha só os 8 candidatos do prompt.
    public static ResultadoPaginasDificeis GerarPaginasDificeisComDescartes(
        IReadOnlyList<LivroResumo> catalogo,
        IReadOnlyList<ClienteTreino> clientes,
        IReadOnlyDictionary<int, int> vendidos,
        OpcoesDataset opcoes)
    {
        var reservadas = BancoPerguntas.PerguntasReservadasAvaliacao.Select(TextoNormalizador.Normalizar).ToHashSet();
        var exemplos = new List<ExemploTreino>();
        var semResultadosFalso = 0;

        foreach (var cliente in clientes.Where(c => !opcoes.ClientesForaDoTreino.Contains(c.Codigo)).OrderBy(c => c.Codigo, StringComparer.Ordinal))
        {
            var rng = new Random(StableHash($"{opcoes.Semente}|paginas|{cliente.Codigo}"));
            var compras = cliente.Compras.OrderBy(c => c.DataCompra).ThenBy(c => c.Livro.Id).ToList();
            var s = new Situacao(catalogo, cliente, compras, vendidos, BancoPerguntas.Padrao, null);

            var gerados = 0;
            foreach (var c in CenariosDificeis(s).OrderBy(_ => rng.Next()).ToList())
            {
                if (gerados == DificeisPorCliente) break;
                if (reservadas.Contains(TextoNormalizador.Normalizar(c.Pergunta))) continue;

                var rascunho = PaginasComLimite(s, rng, c.Pergunta, c.Frase, c.Maximo, c.Limite, c.Curto);
                if (rascunho is null || !PreferidoPassaDoLimitePorPouco(s, rascunho.Contexto, c.Maximo, c.Limite)) continue;

                if (rascunho.Tipo == "sem_resultados" && ExisteNoCatalogo(catalogo, c.Maximo, c.Limite))
                {
                    semResultadosFalso++;
                    continue;
                }

                rascunho = rascunho with { Regras = rascunho.Regras.Append("paginas_dificil").ToList() };
                var json = SerializarResposta(rascunho);
                if (!RespostaValidator.Validar(json, rascunho.Contexto, catalogo).Valido) continue;

                exemplos.Add(new ExemploTreino(cliente.Codigo, compras.Count, rascunho.Tipo, rascunho.Contexto,
                    PromptBuilder.MontarComResposta(rascunho.Contexto, json), rascunho.Regras));
                gerados++;
            }
        }
        return new ResultadoPaginasDificeis(exemplos, semResultadosFalso);
    }

    // Algum livro ativo e com estoque atende o limite?
    private static bool ExisteNoCatalogo(IReadOnlyList<LivroResumo> catalogo, bool maximo, int limite) =>
        catalogo.Any(l => l.Disponivel && (maximo ? l.NumeroPaginas <= limite : l.NumeroPaginas >= limite));

    private sealed record CenarioPaginas(string Pergunta, string Frase, bool Maximo, int Limite, bool Curto);

    // Limites "redondos" (múltiplos de 50) logo abaixo/acima das páginas do 1º preferido, dentro da margem
    private static IEnumerable<CenarioPaginas> CenariosDificeis(Situacao s)
    {
        var preferido = PrimeiroPreferido(s, s.Contexto(BancoPerguntas.PedidosPorPaginas.Curto[0]));
        if (preferido is null) yield break;
        var p = preferido.NumeroPaginas;

        if (p > LimiteCurto && (p - LimiteCurto) / (double)LimiteCurto <= MargemDificil)
            foreach (var pergunta in BancoPerguntas.PedidosPorPaginas.Curto)
                yield return new CenarioPaginas(pergunta, string.Empty, true, LimiteCurto, true);

        var abaixo = (p - 1) / 50 * 50;
        var acima = (p / 50 + 1) * 50;
        foreach (var (modelo, maximo, ajuste) in BancoPerguntas.PedidosPorPaginas.Operadores)
        {
            var n = maximo ? abaixo : acima;
            if (n < 50 || Math.Abs(p - n) / (double)n > MargemDificil) continue;
            var frase = modelo.Replace("{n}", n.ToString(CultureInfo.InvariantCulture));
            foreach (var m in BancoPerguntas.PedidosPorPaginas.Modelos)
                yield return new CenarioPaginas(m.Replace("{frase}", frase), frase, maximo, n + ajuste, false);
        }
    }

    // O 1º candidato (na ordem em que o modelo os vê) de uma categoria preferida do cliente
    private static LivroResumo? PrimeiroPreferido(Situacao s, ContextoPrompt ctx) =>
        ctx.Candidatos.FirstOrDefault(l => s.Perfil.CategoriasPreferidas.Contains(TextoNormalizador.Normalizar(l.Categoria)));

    private static bool PreferidoPassaDoLimitePorPouco(Situacao s, ContextoPrompt ctx, bool maximo, int limite)
    {
        var p = PrimeiroPreferido(s, ctx);
        if (p is null) return false;
        var viola = maximo ? p.NumeroPaginas > limite : p.NumeroPaginas < limite;
        return viola && Math.Abs(p.NumeroPaginas - limite) / (double)limite <= MargemDificil;
    }

    // Mesmas regras do v1: filtro rígido por páginas, Pontuar e o primeiro; mesmas frases
    private static Rascunho? PaginasComLimite(Situacao s, Random rng, string pergunta, string frase, bool maximo, int limite, bool curto)
    {
        var ctx = s.Contexto(pergunta);
        var criterios = new CriteriosPedido(null, null, maximo ? limite : null, maximo ? null : limite);
        var elegiveis = Pontuar(s, ctx.Candidatos.Where(l => maximo ? l.NumeroPaginas <= limite : l.NumeroPaginas >= limite));

        if (elegiveis.Count == 0)
            return curto ? null : Sem(ctx, criterios, TextoSemLivroNoLimite(rng, $"um livro {frase}"));

        var escolhido = elegiveis.Take(1).ToList();
        return Recomendar(ctx, escolhido, criterios, curto ? TextoCurto(escolhido[0]) : TextoLivroNoLimite(rng, escolhido[0].Livro));
    }

    private static string TextoCategoriaInexistente(string categoria) =>
        $"Não encontrei livros de {categoria} no catálogo. Posso sugerir uma leitura de outra categoria, se você quiser.";

    // Semente estável a partir de um texto (o hash do .NET muda a cada execução)
    public static int SementeEstavel(string texto) => StableHash(texto);

    private static string SerializarResposta(Rascunho rascunho) => JsonSerializer.Serialize(new
    {
        tipo = rascunho.Tipo,
        resposta = rascunho.Resposta,
        livros = rascunho.Livros,
        criterios = CriteriosParaJson(rascunho.Criterios)
    }, JsonOpcoes);

    // ---------------- Tipos de pergunta ----------------

    private sealed record Rascunho(
        ContextoPrompt Contexto, string Tipo, string Resposta,
        IReadOnlyList<int> Livros, CriteriosPedido Criterios, IReadOnlyList<string> Regras);

    private sealed record Pontuado(LivroResumo Livro, int Pontos, List<string> Regras, LivroResumo? Referencia);

    private sealed class Situacao
    {
        private readonly Func<string, string>? _ajustarPergunta;

        public Situacao(IReadOnlyList<LivroResumo> catalogo, ClienteTreino cliente, List<CompraHistorico> historico,
            IReadOnlyDictionary<int, int> vendidos, BancoPerguntas banco, Func<string, string>? ajustarPergunta)
        {
            Catalogo = catalogo;
            Cliente = cliente;
            Historico = historico;
            Vendidos = vendidos;
            Banco = banco;
            _ajustarPergunta = ajustarPergunta;
            IdsComprados = historico.Select(h => h.Livro.Id).ToHashSet();
            Perfil = PerfilLeitor.Criar(cliente.Preferencias, historico.Select(h => h.Livro));
        }

        public IReadOnlyList<LivroResumo> Catalogo { get; }
        public ClienteTreino Cliente { get; }
        public List<CompraHistorico> Historico { get; }   // do mais antigo para o mais recente
        public IReadOnlyDictionary<int, int> Vendidos { get; }
        public BancoPerguntas Banco { get; }
        public HashSet<int> IdsComprados { get; }
        public PerfilLeitor Perfil { get; }

        // Exatamente o que o ChatService faz em produção
        public ContextoPrompt Contexto(string pergunta)
        {
            var p = _ajustarPergunta is null ? pergunta : _ajustarPergunta(pergunta);
            return new(
                Cliente.Codigo,
                Cliente.Preferencias,
                Historico,
                SelecaoLivros.BuscarCitados(Catalogo, p),
                SelecaoLivros.SelecionarRecomendaveis(Catalogo, IdsComprados, p, Perfil, Vendidos),
                p);
        }
    }

    private static Rascunho? RecomendacaoGenerica(Situacao s, Random rng)
    {
        var ctx = s.Contexto(PickPergunta(rng, s.Banco.Genericas));
        var elegiveis = Pontuar(s, ctx.Candidatos);
        if (elegiveis.Count == 0) return null;

        var escolhidos = Escolher(rng, elegiveis);
        return Recomendar(ctx, escolhidos, SemCriterios, TextoRecomendacao(rng, ctx, escolhidos));
    }

    private static Rascunho? RecomendacaoPorCategoria(Situacao s, Random rng)
    {
        var categoria = EscolherCategoria(s, rng);
        var ctx = s.Contexto(PickPergunta(rng, s.Banco.PorCategoria).Replace("{cat}", FormatarCategoria(categoria, rng)));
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
        var (pergunta, curto) = PickPergunta(rng, s.Banco.PorContexto);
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
        return Recomendar(ctx, unico, new CriteriosPedido(null, null, LimiteCurto, null), TextoCurto(unico[0]));
    }

    private static string TextoCurto(Pontuado escolhido)
    {
        var livro = escolhido.Livro;
        var clausula = escolhido.Regras.Any(r => r.StartsWith("categoria_preferida"))
            ? $" e combina com o seu gosto por {livro.Categoria}"
            : string.Empty;
        return $"Sugiro {Marcador(livro.Id)}, com {livro.NumeroPaginas} páginas. É uma leitura curta{clausula}.";
    }

    private static string TextoSemLivroNoLimite(Random rng, string pedido) => Pick(rng, new[]
    {
        $"Procurei {pedido}, mas nenhum dos títulos disponíveis atende a esse pedido agora. Posso sugerir outra leitura, se você quiser.",
        $"Não encontrei {pedido} entre os títulos disponíveis. Se você flexibilizar o pedido, posso tentar de novo."
    });

    private static string TextoLivroNoLimite(Random rng, LivroResumo livro) => Pick(rng, new[]
    {
        $"Sugiro {Marcador(livro.Id)}, com {livro.NumeroPaginas} páginas, que atende ao seu pedido.",
        $"Uma boa opção é {Marcador(livro.Id)}, com {livro.NumeroPaginas} páginas."
    });

    private static Rascunho? RecomendacaoPorPaginas(Situacao s, Random rng)
    {
        var categoria = rng.Next(100) < 70 ? EscolherCategoria(s, rng) : null;
        var (modelo, maximo, ajuste) = Pick(rng, OperadoresDePaginas);
        var n = Pick(rng, maximo ? LimitesMaximos : LimitesMinimos);
        var limite = n + ajuste;
        var frase = modelo.Replace("{n}", n.ToString(CultureInfo.InvariantCulture));

        var pergunta = categoria is null
            ? PickPergunta(rng, s.Banco.PorPaginasSemCategoria).Replace("{frase}", frase)
            : PickPergunta(rng, s.Banco.PorPaginasComCategoria).Replace("{cat}", FormatarCategoria(categoria, rng)).Replace("{frase}", frase);
        var ctx = s.Contexto(pergunta);
        var criterios = new CriteriosPedido(categoria, null, maximo ? limite : null, maximo ? null : limite);

        var candidatos = ctx.Candidatos
            .Where(l => categoria is null || l.Categoria == categoria)
            .Where(l => maximo ? l.NumeroPaginas <= limite : l.NumeroPaginas >= limite);
        var elegiveis = Pontuar(s, candidatos);

        if (elegiveis.Count == 0)
        {
            var pedido = categoria is null ? $"um livro {frase}" : $"um livro de {categoria} {frase}";
            return Sem(ctx, criterios, TextoSemLivroNoLimite(rng, pedido));
        }

        return Recomendar(ctx, elegiveis.Take(1).ToList(), criterios, TextoLivroNoLimite(rng, elegiveis[0].Livro));
    }

    private static Rascunho? DuvidaSobreLivroCitado(Situacao s, Random rng)
    {
        var livro = Pick(rng, s.Catalogo);
        var m = Marcador(livro.Id);

        var (pergunta, resposta) = rng.Next(4) switch
        {
            0 => (PickPergunta(rng, s.Banco.LivroCitadoPaginas),
                  Pick(rng, new[] { $"{m} tem {livro.NumeroPaginas} páginas.", $"O livro {m} tem {livro.NumeroPaginas} páginas." })),
            1 => (PickPergunta(rng, s.Banco.LivroCitadoAutor),
                  Pick(rng, new[] { $"{m} é de {livro.Autor}.", $"O autor de {m} é {livro.Autor}." })),
            2 => (PickPergunta(rng, s.Banco.LivroCitadoCategoria),
                  $"{m} é da categoria {livro.Categoria}."),
            _ => (PickPergunta(rng, s.Banco.LivroCitadoDisponivel),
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
            var vazio = s.Contexto(PickPergunta(rng, s.Banco.HistoricoVazio));
            return new Rascunho(vazio, "duvida", "Não encontrei compras no seu histórico.", Array.Empty<int>(), SemCriterios, new[] { "historico_vazio" });
        }

        var ultimo = s.Historico[^1];
        var m = Marcador(ultimo.Livro.Id);

        switch (rng.Next(4))
        {
            case 0:
            {
                var ctx = s.Contexto(PickPergunta(rng, s.Banco.UltimoLivro));
                var data = DateTime.ParseExact(PromptBuilder.FormatarData(ultimo.DataCompra), "yyyy-MM-dd", CultureInfo.InvariantCulture)
                    .ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
                return new Rascunho(ctx, "duvida", $"O último livro que você comprou foi {m}, em {data}.",
                    new[] { ultimo.Livro.Id }, SemCriterios, new[] { "ultimo_livro" });
            }
            case 1:
            {
                var ctx = s.Contexto(PickPergunta(rng, s.Banco.PaginasUltimoLivro));
                return new Rascunho(ctx, "duvida", $"O último livro que você comprou foi {m}, com {ultimo.Livro.NumeroPaginas} páginas.",
                    new[] { ultimo.Livro.Id }, SemCriterios, new[] { "ultimo_livro" });
            }
            case 2:
            {
                var ctx = s.Contexto(PickPergunta(rng, s.Banco.CategoriaUltimoLivro));
                return new Rascunho(ctx, "duvida", $"O último livro que você comprou, {m}, é da categoria {ultimo.Livro.Categoria}.",
                    new[] { ultimo.Livro.Id }, SemCriterios, new[] { "ultimo_livro" });
            }
            default:
            {
                var ctx = s.Contexto(PickPergunta(rng, s.Banco.LivrosComprados));
                var recentes = s.Historico.AsEnumerable().Reverse().Take(3).Select(h => Marcador(h.Livro.Id)).ToList();
                return new Rascunho(ctx, "duvida", $"Suas compras mais recentes foram {Juntar(recentes)}.",
                    Array.Empty<int>(), SemCriterios, new[] { "historico" });
            }
        }
    }

    private static Rascunho? LivroInexistente(Situacao s, Random rng)
    {
        var titulo = PickPergunta(rng, s.Banco.TitulosInexistentes);
        var ctx = s.Contexto(PickPergunta(rng, s.Banco.TituloInexistente).Replace("{t}", titulo));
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
            var categoria = PickPergunta(rng, s.Banco.CategoriasInexistentes);
            var ctx = s.Contexto(PickPergunta(rng, s.Banco.CategoriaInexistente).Replace("{c}", categoria.ToLower(PtBr)));
            return Sem(ctx, new CriteriosPedido(categoria, null, null, null), TextoCategoriaInexistente(categoria));
        }

        var (pergunta, assunto) = PickPergunta(rng, s.Banco.FormatosIndisponiveis);
        return Sem(s.Contexto(pergunta), SemCriterios,
            $"Não tenho informação sobre {assunto} no catálogo. Posso ajudar com os livros disponíveis, se quiser.");
    }

    private static Rascunho? PremissaInviavel(Situacao s, Random rng)
    {
        var (pergunta, frase, fecho) = PickPergunta(rng, s.Banco.Inviaveis);
        var ctx = s.Contexto(pergunta);
        return new Rascunho(ctx, "premissa_inviavel", $"{frase} {fecho ?? Pick(rng, FechosGenericos)}",
            Array.Empty<int>(), SemCriterios, new[] { "premissa_inviavel" });
    }

    private static Rascunho? ForaDoTema(Situacao s, Random rng)
    {
        var ctx = s.Contexto(PickPergunta(rng, s.Banco.ForaDoTema));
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

    // Perguntas do banco: lista de um item NÃO consome o Random. Assim as perguntas que eram fixas no
    // código (banco Padrao) mantêm a mesma sequência aleatória e o dataset v1 continua idêntico.
    private static T PickPergunta<T>(Random rng, IReadOnlyList<T> itens) => itens.Count == 1 ? itens[0] : Pick(rng, itens);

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
