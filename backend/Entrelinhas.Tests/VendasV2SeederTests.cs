using Entrelinhas.Api.Data;
using Entrelinhas.Api.Models;
using Entrelinhas.Api.Services.Chatbot;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Entrelinhas.Tests;

public class VendasV2SeederTests
{
    private static readonly DateTime Agora = new(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);

    private static async Task<ApplicationDbContext> Banco()
    {
        var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        await new ChatbotSeeder(db).ExecutarAsync();
        return db;
    }

    private static List<(string Cliente, int LivroId, DateTime Data)> PedidosV2(ApplicationDbContext db) =>
        db.Pedidos.Include(p => p.Itens).Include(p => p.Historico).Include(p => p.Cliente)
            .Where(p => p.Historico.Any(h => h.Observacao == VendasV2Seeder.Observacao))
            .AsEnumerable()
            .Select(p => (p.Cliente!.Codigo, p.Itens.Single().LivroId, p.DataCriacao))
            .ToList();

    [Fact]
    public async Task Seed_UmOuDoisPedidosParaS003aS009EIgnoraOsDemais()
    {
        var db = await Banco();

        var r = await new VendasV2Seeder(db).ExecutarAsync(Agora);

        var pedidos = PedidosV2(db);
        Assert.Equal(r.Pedidos, pedidos.Count);
        Assert.Equal(7, r.Clientes);
        Assert.Equal(VendasV2Seeder.Clientes, pedidos.Select(p => p.Cliente).Distinct().OrderBy(c => c));
        Assert.All(pedidos.GroupBy(p => p.Cliente), g => Assert.InRange(g.Count(), 1, 2));
        Assert.DoesNotContain(pedidos, p => p.Cliente is "S001" or "S002" or "S010");
    }

    [Fact]
    public async Task Seed_LivrosAtivosComEstoqueQueOClienteAindaNaoTinha()
    {
        var db = await Banco();
        var antes = db.Pedidos.Include(p => p.Itens).Include(p => p.Cliente).AsEnumerable()
            .SelectMany(p => p.Itens.Select(i => (p.Cliente!.Codigo, i.LivroId))).ToHashSet();

        await new VendasV2Seeder(db).ExecutarAsync(Agora);

        var livros = db.Livros.ToDictionary(l => l.Id);
        foreach (var (cliente, livroId, data) in PedidosV2(db))
        {
            Assert.True(livros[livroId].Ativo && livros[livroId].QuantidadeEstoque > 0);
            Assert.DoesNotContain((cliente, livroId), antes);
            Assert.InRange(data, Agora, Agora.AddMinutes(1));
        }
        Assert.All(PedidosV2(db).GroupBy(p => p.Cliente), g => Assert.Equal(g.Count(), g.Select(p => p.LivroId).Distinct().Count()));
    }

    [Fact]
    public async Task Seed_PedidoEntregueSemBaixaDeEstoque()
    {
        var db = await Banco();
        var estoque = db.Livros.ToDictionary(l => l.Id, l => l.QuantidadeEstoque);

        await new VendasV2Seeder(db).ExecutarAsync(Agora);

        Assert.Equal(estoque, db.Livros.ToDictionary(l => l.Id, l => l.QuantidadeEstoque));
        Assert.All(db.Pedidos.Where(p => p.Historico.Any(h => h.Observacao == VendasV2Seeder.Observacao)).ToList(),
            p => Assert.Equal(StatusPedido.Entregue, p.Status));
    }

    [Fact]
    public async Task Seed_EhIdempotenteEDeterministico()
    {
        var db = await Banco();
        await new VendasV2Seeder(db).ExecutarAsync(Agora);
        var primeira = PedidosV2(db).Select(p => (p.Cliente, p.LivroId)).OrderBy(p => p).ToList();

        var segunda = await new VendasV2Seeder(db).ExecutarAsync(Agora.AddDays(1));

        Assert.Equal(new SeedVendasV2Resultado(0, 0), segunda);
        var outroBanco = await Banco();
        await new VendasV2Seeder(outroBanco).ExecutarAsync(Agora);
        Assert.Equal(primeira, PedidosV2(outroBanco).Select(p => (p.Cliente, p.LivroId)).OrderBy(p => p).ToList());
    }
}
