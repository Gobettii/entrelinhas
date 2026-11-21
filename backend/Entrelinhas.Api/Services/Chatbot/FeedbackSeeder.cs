using Entrelinhas.Api.Data;
using Entrelinhas.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Entrelinhas.Api.Services.Chatbot;

public sealed record SeedFeedbackResultado(int Mensagens, int Avaliacoes, int Uteis, int NaoUteis);

// Uma pergunta e sua resposta, prontas para gravar como o ChatService grava
public sealed record ConversaPlanejada(
    string ClienteCodigo,
    string Pergunta,                 // já mascarada, como o ChatService grava
    ExemploGerado Exemplo,
    DateTime DataPergunta,
    DateTime DataResposta,
    bool Util,
    string? Plantado);               // motivo do caso plantado (null = caso comum)

// Passo 9: histórico de chat de TESTE com avaliações, sem chamar o Ollama. Só em Development.
// Nunca cria para os clientes da apresentação (S001, S002). Idempotente por cliente (Q5): pula o cliente
// que já tenha alguma das perguntas planejadas para ele.
// Limitação declarada (Q4): VersaoModeloId = NULL marca "nenhum modelo gerou", mas conversas reais também
// ficam NULL enquanto nenhuma versão estiver ativa.
public class FeedbackSeeder
{
    private static readonly TipoPergunta[] Tipos = Enum.GetValues<TipoPergunta>();
    private const int TentativasPorTipo = 3;

    private readonly ApplicationDbContext _db;

    public FeedbackSeeder(ApplicationDbContext db) => _db = db;

    public async Task<SeedFeedbackResultado> ExecutarAsync(DateTime agoraUtc, CancellationToken ct = default)
    {
        var (catalogo, clientes, vendidos, idsPorCodigo) = await CarregarAsync(ct);
        var plano = Planejar(catalogo, clientes, vendidos, agoraUtc);

        _db.UsuarioResponsavel = "Seed feedback"; // RNF0012
        var mensagens = 0;
        var uteis = 0;
        var naoUteis = 0;

        foreach (var doCliente in plano.GroupBy(c => c.ClienteCodigo))
        {
            var clienteId = idsPorCodigo[doCliente.Key];
            var perguntas = doCliente.Select(c => c.Pergunta).ToHashSet();
            var jaSemeado = await _db.MensagensChat.AnyAsync(
                m => m.ClienteId == clienteId && m.Papel == PapelMensagem.Cliente && perguntas.Contains(m.Texto), ct);
            if (jaSemeado) continue;

            foreach (var c in doCliente)
            {
                _db.MensagensChat.Add(new MensagemChat
                {
                    ClienteId = clienteId,
                    Papel = PapelMensagem.Cliente,
                    Texto = c.Pergunta,
                    DataCriacao = c.DataPergunta
                });
                var resposta = new MensagemChat
                {
                    ClienteId = clienteId,
                    Papel = PapelMensagem.Assistente,
                    Texto = c.Exemplo.Validacao.TextoFinal!,
                    TipoResposta = c.Exemplo.Tipo,
                    LivroIds = c.Exemplo.Validacao.Resposta!.Livros.ToList(),
                    ContextoJson = ChatService.SerializarContexto(PromptBuilder.Montar(c.Exemplo.Contexto)),
                    SaidaBruta = c.Exemplo.RespostaJson,
                    VersaoModeloId = null,
                    ResultadoValidacao = c.Exemplo.Validacao.Motivo, // "ok"
                    Tentativas = 1,
                    DataCriacao = c.DataResposta
                };
                _db.MensagensChat.Add(resposta);
                _db.FeedbacksResposta.Add(new FeedbackResposta
                {
                    MensagemChat = resposta,
                    Util = c.Util,
                    DataCriacao = c.DataResposta.AddMinutes(5)
                });
                // Uma conversa por vez, na ordem: a pergunta recebe Id menor que a resposta
                await _db.SaveChangesAsync(ct);

                mensagens += 2;
                if (c.Util) uteis++; else naoUteis++;
            }
        }

        return new SeedFeedbackResultado(mensagens, uteis + naoUteis, uteis, naoUteis);
    }

    // Função pura: decide perguntas, respostas, datas e avaliações. Determinística para a mesma entrada.
    public static IReadOnlyList<ConversaPlanejada> Planejar(
        IReadOnlyList<LivroResumo> catalogo,
        IReadOnlyList<ClienteTreino> clientes,
        IReadOnlyDictionary<int, int> vendidos,
        DateTime agoraUtc)
    {
        var resultado = new List<ConversaPlanejada>();
        var apresentacao = ChatbotSeedDados.ClientesDaApresentacao.ToHashSet();

        foreach (var cliente in clientes.Where(c => !apresentacao.Contains(c.Codigo)).OrderBy(c => c.Codigo, StringComparer.Ordinal))
        {
            var rng = new Random(GeradorDataset.SementeEstavel($"{FeedbackSeedDados.Semente}|{cliente.Codigo}"));
            var itens = new List<(ExemploGerado Exemplo, string Pergunta, bool? Forcado, string? Plantado)>();

            // Os 10 montadores, em ordem embaralhada por cliente
            foreach (var tipo in Tipos.OrderBy(_ => rng.Next()))
            {
                var exemplo = Tentar(tipo, catalogo, cliente, vendidos, rng, Mascarar);
                if (exemplo is null) continue;

                var plantado = (tipo, exemplo.Tipo) switch
                {
                    (TipoPergunta.PremissaInviavel, _) when FeedbackSeedDados.PremissaInviavelUtil.Contains(cliente.Codigo) => "premissa_inviavel_util",
                    (TipoPergunta.LivroInexistente, "livro_inexistente") when FeedbackSeedDados.LivroInexistenteUtil.Contains(cliente.Codigo) => "livro_inexistente_util",
                    _ => null
                };
                itens.Add((exemplo, exemplo.Contexto.Pergunta, plantado is null ? null : true, plantado));
            }

            // Pergunta com dado pessoal: o chat mascara na entrada, a exportação descarta (Q1)
            if (FeedbackSeedDados.DadoPessoalNaPergunta.TryGetValue(cliente.Codigo, out var dado))
            {
                var exemplo = Tentar(TipoPergunta.RecomendacaoGenerica, catalogo, cliente, vendidos, rng, p => Mascarar($"{p} {dado}"));
                if (exemplo is not null) itens.Add((exemplo, exemplo.Contexto.Pergunta, true, "dado_pessoal"));
            }

            // A mesma pergunta, com o mesmo contexto, repetida pelo mesmo cliente: mesmo prompt (Q2)
            if (cliente.Codigo == FeedbackSeedDados.ClienteComPerguntaRepetida)
            {
                var original = itens.FindIndex(i => i.Exemplo.Tipo == "recomendacao");
                if (original >= 0)
                {
                    itens[original] = itens[original] with { Forcado = true, Plantado = "duplicata_original" };
                    itens.Add(itens[original] with { Plantado = "duplicata" });
                }
            }

            // Datas espalhadas nos últimos 14 dias, em ordem; a resposta vem segundos depois da pergunta
            var inicio = agoraUtc.AddDays(-14);
            var passoHoras = (14 * 24 - 2) / (double)Math.Max(itens.Count, 1);
            for (var i = 0; i < itens.Count; i++)
            {
                var (exemplo, pergunta, forcado, plantado) = itens[i];
                var dataPergunta = inicio.AddHours(i * passoHoras).AddMinutes(rng.Next(0, 50));
                var dataResposta = dataPergunta.AddSeconds(rng.Next(3, 45));
                var util = forcado ?? rng.Next(100) < FeedbackSeedDados.PercentualUtil;
                resultado.Add(new ConversaPlanejada(cliente.Codigo, pergunta, exemplo, dataPergunta, dataResposta, util, plantado));
            }
        }

        return resultado;
    }

    // Como o ChatService: o que vai ao modelo e ao banco já está mascarado
    private static string Mascarar(string pergunta) => MascaradorDados.Mascarar(pergunta).Texto;

    private static ExemploGerado? Tentar(
        TipoPergunta tipo, IReadOnlyList<LivroResumo> catalogo, ClienteTreino cliente, IReadOnlyDictionary<int, int> vendidos,
        Random rng, Func<string, string> ajustar)
    {
        for (var t = 0; t < TentativasPorTipo; t++)
        {
            var exemplo = GeradorDataset.Responder(tipo, catalogo, cliente, cliente.Compras, vendidos, rng, FeedbackSeedDados.Variado, ajustar);
            if (exemplo is not null) return exemplo;
        }
        return null;
    }

    // Mesma leitura do CandidatosService/DatasetService: catálogo, compras aprovadas em diante e mais vendidos
    private async Task<(List<LivroResumo>, List<ClienteTreino>, Dictionary<int, int>, Dictionary<string, int>)> CarregarAsync(CancellationToken ct)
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

        var codigos = ChatbotSeedDados.Clientes.Select(c => c.Codigo)
            .Except(ChatbotSeedDados.ClientesDaApresentacao).ToList();
        var clientesDb = await _db.Clientes.AsNoTracking()
            .Where(c => c.Ativo && codigos.Contains(c.Codigo))
            .Select(c => new { c.Id, c.Codigo })
            .ToListAsync(ct);
        var ids = clientesDb.Select(c => c.Id).ToList();

        var preferencias = await _db.PreferenciasCliente.AsNoTracking().Where(p => ids.Contains(p.ClienteId)).ToListAsync(ct);
        var compras = await _db.Pedidos.AsNoTracking()
            .Where(p => ids.Contains(p.ClienteId) && statusCompra.Contains(p.Status))
            .SelectMany(p => p.Itens.Select(i => new { p.ClienteId, i.LivroId, p.DataCriacao }))
            .ToListAsync(ct);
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
                   .Select(x => new CompraHistorico(porId[x.LivroId], x.DataCriacao)).ToList())).ToList();

        return (catalogo, clientes, vendidos, clientesDb.ToDictionary(c => c.Codigo, c => c.Id));
    }
}
