using Entrelinhas.Api.Data;
using Entrelinhas.Api.Models;
using Entrelinhas.Api.Services.Chatbot;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Entrelinhas.Tests;

public class LimpezaApresentacaoTests
{
    // Seed do chatbot + conversa, avaliação e preferência de Conversa para S001, S002 e S003
    private static async Task<(ApplicationDbContext Db, Dictionary<string, int> Ids)> Banco()
    {
        var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        await new ChatbotSeeder(db).ExecutarAsync();
        db.VersoesModelo.Add(new VersaoModelo { Nome = "entrelinhas-rec:v1", Ativa = true, Aprovada = true, DataCriacao = DateTime.UtcNow, HashDataset = "x" });
        var ids = db.Clientes.ToDictionary(c => c.Codigo, c => c.Id);

        foreach (var codigo in new[] { "S001", "S001", "S002", "S003" })
        {
            db.MensagensChat.Add(new MensagemChat { ClienteId = ids[codigo], Papel = PapelMensagem.Cliente, Texto = "Qual livro?", DataCriacao = DateTime.UtcNow });
            var resposta = new MensagemChat
            {
                ClienteId = ids[codigo], Papel = PapelMensagem.Assistente, Texto = "Sugiro O Hobbit.", LivroIds = new List<int> { 1 },
                ResultadoValidacao = "ok", Tentativas = 1, DataCriacao = DateTime.UtcNow
            };
            db.MensagensChat.Add(resposta);
            db.FeedbacksResposta.Add(new FeedbackResposta { MensagemChat = resposta, Util = true, DataCriacao = DateTime.UtcNow });
        }
        foreach (var codigo in new[] { "S001", "S002", "S003" })
            db.PreferenciasCliente.Add(new PreferenciaCliente
            {
                ClienteId = ids[codigo], Tipo = TipoPreferencia.Autor, Valor = "Stephen King", Origem = OrigemPreferencia.Conversa, DataCriacao = DateTime.UtcNow
            });
        await db.SaveChangesAsync();
        return (db, ids);
    }

    private static (int Mensagens, int Feedbacks, int PrefConversa, int PrefPerfil) Do(ApplicationDbContext db, int clienteId) => (
        db.MensagensChat.Count(m => m.ClienteId == clienteId),
        db.FeedbacksResposta.Count(f => f.MensagemChat!.ClienteId == clienteId),
        db.PreferenciasCliente.Count(p => p.ClienteId == clienteId && p.Origem == OrigemPreferencia.Conversa),
        db.PreferenciasCliente.Count(p => p.ClienteId == clienteId && p.Origem == OrigemPreferencia.Perfil));

    [Fact]
    public async Task SimulacaoContaENaoApagaNada()
    {
        var (db, _) = await Banco();
        var antes = (db.MensagensChat.Count(), db.FeedbacksResposta.Count(), db.PreferenciasCliente.Count());

        var c = await new LimpezaApresentacao(db).ContarAsync();

        Assert.Equal(new ContagemLimpeza(6, 3, 2), c); // S001: 4 msgs, 2 avaliações; S002: 2 msgs, 1 avaliação; 1 pref. Conversa cada
        Assert.Equal(antes, (db.MensagensChat.Count(), db.FeedbacksResposta.Count(), db.PreferenciasCliente.Count()));
    }

    [Fact]
    public async Task ConfirmarApagaSoOChatEAsPreferenciasDeConversaDeS001ES002()
    {
        var (db, ids) = await Banco();
        var perfilS001 = Do(db, ids["S001"]).PrefPerfil;
        var perfilS002 = Do(db, ids["S002"]).PrefPerfil;

        var c = await new LimpezaApresentacao(db).LimparAsync();

        Assert.Equal(new ContagemLimpeza(6, 3, 2), c);
        Assert.Equal((0, 0, 0, perfilS001), Do(db, ids["S001"]));   // preferências de Perfil intactas
        Assert.Equal((0, 0, 0, perfilS002), Do(db, ids["S002"]));
        Assert.True(perfilS001 > 0);
    }

    [Fact]
    public async Task OutrosClientesFicamIntactos()
    {
        var (db, ids) = await Banco();
        var s003 = Do(db, ids["S003"]);
        var outros = ids.Where(i => !ChatbotSeedDados.ClientesDaApresentacao.Contains(i.Key)).ToDictionary(i => i.Key, i => Do(db, i.Value));

        await new LimpezaApresentacao(db).LimparAsync();

        Assert.Equal((2, 1, 1, s003.PrefPerfil), Do(db, ids["S003"]));
        Assert.All(outros, o => Assert.Equal(o.Value, Do(db, ids[o.Key])));
    }

    [Fact]
    public async Task NaoTocaEmPedidosLivrosNemVersoes()
    {
        var (db, _) = await Banco();
        var antes = (db.Pedidos.Count(), db.Set<ItemPedido>().Count(), db.Livros.Count(), db.VersoesModelo.Count(), db.Clientes.Count());

        await new LimpezaApresentacao(db).LimparAsync();

        Assert.Equal(antes, (db.Pedidos.Count(), db.Set<ItemPedido>().Count(), db.Livros.Count(), db.VersoesModelo.Count(), db.Clientes.Count()));
    }

    [Fact]
    public async Task RodarDeNovoNaoApagaMaisNada()
    {
        var (db, _) = await Banco();
        await new LimpezaApresentacao(db).LimparAsync();

        Assert.Equal(new ContagemLimpeza(0, 0, 0), await new LimpezaApresentacao(db).LimparAsync());
    }
}
