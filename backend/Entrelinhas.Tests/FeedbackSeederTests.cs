using System.Text.Json;
using Entrelinhas.Api.Data;
using Entrelinhas.Api.Models;
using Entrelinhas.Api.Services.Chatbot;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Entrelinhas.Tests;

public class FeedbackSeederTests
{
    private static readonly DateTime Agora = new(2026, 11, 21, 12, 0, 0, DateTimeKind.Utc);

    private static async Task<ApplicationDbContext> BancoComSeedDoChatbot()
    {
        var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        await new ChatbotSeeder(db).ExecutarAsync();
        return db;
    }

    private static async Task<(ApplicationDbContext Db, SeedFeedbackResultado Resultado)> Semear()
    {
        var db = await BancoComSeedDoChatbot();
        var r = await new FeedbackSeeder(db).ExecutarAsync(Agora);
        return (db, r);
    }

    // Mesmo cenário do seed (ChatbotSeedDados), em memória, para revalidar o plano
    private static (List<LivroResumo> Catalogo, List<ClienteTreino> Clientes, Dictionary<int, int> Vendidos) Cenario()
    {
        var catalogo = ChatbotSeedDados.Livros
            .Select((s, i) => new LivroResumo(i + 1, s.Titulo, s.Autor, s.Categoria, s.Paginas, s.Sinopse, s.Ativo && s.Estoque > 0))
            .ToList();
        var porTitulo = catalogo.ToDictionary(l => l.Titulo);
        var clientes = ChatbotSeedDados.Clientes.Select(c => new ClienteTreino(
            c.Codigo,
            c.Categorias.Select(x => new PreferenciaCliente { Tipo = TipoPreferencia.Categoria, Valor = x })
                .Concat(c.Autores.Select(x => new PreferenciaCliente { Tipo = TipoPreferencia.Autor, Valor = x })).ToList(),
            c.Compras.Select(x => new CompraHistorico(porTitulo[x.Titulo],
                DateTime.SpecifyKind(DateTime.ParseExact(x.Data, "yyyy-MM-dd", null).AddHours(15), DateTimeKind.Utc))).ToList()
        )).ToList();
        var vendidos = clientes.SelectMany(c => c.Compras).GroupBy(c => c.Livro.Id).ToDictionary(g => g.Key, g => g.Count());
        return (catalogo, clientes, vendidos);
    }

    [Fact]
    public async Task Seed_NaoCriaNadaParaOsClientesDaApresentacao()
    {
        var (db, _) = await Semear();

        var idsApresentacao = db.Clientes.Where(c => ChatbotSeedDados.ClientesDaApresentacao.Contains(c.Codigo)).Select(c => c.Id).ToList();
        Assert.Equal(2, idsApresentacao.Count);
        Assert.DoesNotContain(db.MensagensChat.ToList(), m => idsApresentacao.Contains(m.ClienteId));
    }

    [Fact]
    public async Task Seed_EhIdempotente()
    {
        var (db, primeira) = await Semear();
        var mensagens = db.MensagensChat.Count();

        var segunda = await new FeedbackSeeder(db).ExecutarAsync(Agora.AddDays(3)); // outra data: a chave não é a data

        Assert.True(primeira.Mensagens > 0);
        Assert.Equal(new SeedFeedbackResultado(0, 0, 0, 0), segunda);
        Assert.Equal(mensagens, db.MensagensChat.Count());
    }

    [Fact]
    public void Plano_TodaRespostaPassaNoValidador()
    {
        var (catalogo, clientes, vendidos) = Cenario();

        var plano = FeedbackSeeder.Planejar(catalogo, clientes, vendidos, Agora);

        Assert.NotEmpty(plano);
        foreach (var c in plano)
        {
            var v = RespostaValidator.Validar(c.Exemplo.RespostaJson, c.Exemplo.Contexto, catalogo);
            Assert.True(v.Valido, $"{c.ClienteCodigo} | {c.Pergunta} | {v.Motivo}");
        }
    }

    [Fact]
    public async Task Seed_GravaComoOChatService()
    {
        var (db, r) = await Semear();

        var assistente = db.MensagensChat.Where(m => m.Papel == PapelMensagem.Assistente).ToList();
        Assert.Equal(r.Mensagens / 2, assistente.Count);
        Assert.All(assistente, m =>
        {
            Assert.Null(m.VersaoModeloId);
            Assert.Equal(1, m.Tentativas);
            Assert.Equal("ok", m.ResultadoValidacao);
            Assert.False(string.IsNullOrEmpty(m.SaidaBruta));
            Assert.False(string.IsNullOrEmpty(m.TipoResposta));

            using var doc = JsonDocument.Parse(m.ContextoJson!);
            Assert.Equal(new[] { "system", "user" }, doc.RootElement.EnumerateArray().Select(e => e.GetProperty("role").GetString()));
            Assert.Equal(PromptBuilder.MensagemSistema, doc.RootElement[0].GetProperty("content").GetString());
        });
    }

    [Fact]
    public async Task Seed_CobreOsSeisTiposEEntre8e12PerguntasPorCliente()
    {
        var (db, _) = await Semear();

        var tipos = db.MensagensChat.Where(m => m.Papel == PapelMensagem.Assistente).Select(m => m.TipoResposta).Distinct().ToList();
        Assert.Equal(
            new[] { "duvida", "fora_do_tema", "livro_inexistente", "premissa_inviavel", "recomendacao", "sem_resultados" },
            tipos.OrderBy(t => t));

        var porCliente = db.MensagensChat.Where(m => m.Papel == PapelMensagem.Cliente).GroupBy(m => m.ClienteId).Select(g => g.Count()).ToList();
        Assert.Equal(8, porCliente.Count); // S003 a S010
        Assert.All(porCliente, n => Assert.InRange(n, 8, 12));
    }

    [Fact]
    public async Task Seed_ProporcaoDeUteisPertoDe70PorCento()
    {
        var (_, r) = await Semear();

        Assert.Equal(r.Avaliacoes, r.Uteis + r.NaoUteis);
        Assert.InRange(r.Uteis / (double)r.Avaliacoes, 0.60, 0.85);
    }

    [Fact]
    public async Task Seed_DatasNosUltimos14DiasComAPerguntaAntesDaResposta()
    {
        var (db, _) = await Semear();

        var todas = db.MensagensChat.OrderBy(m => m.Id).ToList();
        Assert.All(todas, m => Assert.InRange(m.DataCriacao, Agora.AddDays(-14), Agora));
        foreach (var resposta in todas.Where(m => m.Papel == PapelMensagem.Assistente))
        {
            var pergunta = todas.Last(m => m.ClienteId == resposta.ClienteId && m.Papel == PapelMensagem.Cliente && m.Id < resposta.Id);
            Assert.True(pergunta.DataCriacao < resposta.DataCriacao);
        }
    }

    [Fact]
    public async Task Seed_PlantaOsCasosDaExportacao()
    {
        var (db, _) = await Semear();
        var conversas = Conversas(db);

        // Dado pessoal: gravado já mascarado, como o ChatService; nada cru no banco
        var comMarca = conversas.Where(c => c.Pergunta.Contains(MascaradorDados.Marcacao)).ToList();
        Assert.Equal(2, comMarca.Count);
        Assert.All(comMarca, c => Assert.True(c.Util));
        Assert.DoesNotContain(db.MensagensChat.ToList(), m => m.Texto.Contains('@') || m.Texto.Contains("98765"));

        Assert.True(conversas.Count(c => c.Util && c.Tipo == "premissa_inviavel") >= 2);
        Assert.True(conversas.Count(c => c.Util && c.Tipo == "livro_inexistente") >= 2);

        // A mesma pergunta, com o mesmo prompt, duas vezes no mesmo cliente
        var repetidas = conversas.GroupBy(c => c.Prompt).Where(g => g.Count() > 1).ToList();
        var repetida = Assert.Single(repetidas);
        Assert.All(repetida, c => Assert.True(c.Util));
        Assert.Single(repetida.Select(c => c.ClienteId).Distinct());
    }

    [Fact]
    public void BancoVariado_NaoRepeteAsPerguntasDoBancoPadrao()
    {
        static IEnumerable<string> Textos(BancoPerguntas b) =>
            b.Genericas.Concat(b.PorCategoria).Concat(b.PorContexto.Select(x => x.Pergunta))
             .Concat(b.PorPaginasSemCategoria).Concat(b.PorPaginasComCategoria)
             .Concat(b.LivroCitadoPaginas).Concat(b.LivroCitadoAutor).Concat(b.LivroCitadoCategoria).Concat(b.LivroCitadoDisponivel)
             .Concat(b.HistoricoVazio).Concat(b.UltimoLivro).Concat(b.PaginasUltimoLivro).Concat(b.CategoriaUltimoLivro).Concat(b.LivrosComprados)
             .Concat(b.TituloInexistente).Concat(b.CategoriaInexistente).Concat(b.FormatosIndisponiveis.Select(x => x.Pergunta))
             .Concat(b.Inviaveis.Select(x => x.Pergunta)).Concat(b.ForaDoTema);

        Assert.Empty(Textos(FeedbackSeedDados.Variado).Intersect(Textos(BancoPerguntas.Padrao)));
        Assert.Empty(FeedbackSeedDados.Variado.TitulosInexistentes.Intersect(BancoPerguntas.Padrao.TitulosInexistentes));
    }

    [Fact]
    public void BancoVariado_TitulosInexistentesNaoCasamComOCatalogo()
    {
        var (catalogo, _, _) = Cenario();

        foreach (var titulo in FeedbackSeedDados.Variado.TitulosInexistentes)
            Assert.Empty(SelecaoLivros.BuscarCitados(catalogo, $"Vocês vendem {titulo}?"));
    }

    private sealed record Conversa(int ClienteId, string Pergunta, string? Tipo, string Prompt, bool Util);

    private static List<Conversa> Conversas(ApplicationDbContext db)
    {
        var mensagens = db.MensagensChat.OrderBy(m => m.Id).ToList();
        var feedbacks = db.FeedbacksResposta.ToDictionary(f => f.MensagemChatId, f => f.Util);
        return mensagens.Where(m => m.Papel == PapelMensagem.Assistente).Select(r =>
        {
            var pergunta = mensagens.Last(m => m.ClienteId == r.ClienteId && m.Papel == PapelMensagem.Cliente && m.Id < r.Id);
            using var doc = JsonDocument.Parse(r.ContextoJson!);
            return new Conversa(r.ClienteId, pergunta.Texto, r.TipoResposta, doc.RootElement[1].GetProperty("content").GetString()!, feedbacks[r.Id]);
        }).ToList();
    }
}
