using Entrelinhas.Api.Data;
using Entrelinhas.Api.Models;
using Entrelinhas.Api.Services.Chatbot;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Entrelinhas.Tests;

public class ChatbotSeedTests
{
    private static ApplicationDbContext NovoBanco() =>
        new(new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    // ---------- Consistência dos dados ----------

    [Fact]
    public void Livros_TemTituloUnicoESinopseDentroDoLimiteDoPrompt()
    {
        var titulos = ChatbotSeedDados.Livros.Select(l => l.Titulo).ToList();
        Assert.Equal(titulos.Count, titulos.Distinct().Count());
        Assert.All(ChatbotSeedDados.Livros, l => Assert.True(l.Sinopse.Length <= PromptBuilder.MaximoSinopse, l.Titulo));
    }

    [Fact]
    public void Catalogo_TemPeloMenosSeteCategoriasComVariosLivrosCada()
    {
        var porCategoria = ChatbotSeedDados.Livros.GroupBy(l => l.Categoria).ToList();
        Assert.True(porCategoria.Count >= 7);
        Assert.All(porCategoria, g => Assert.True(g.Count() >= 5, g.Key));
    }

    [Fact]
    public void Catalogo_TemLivroEsgotadoEInativoParaTestarDisponibilidade()
    {
        Assert.Contains(ChatbotSeedDados.Livros, l => l.Ativo && l.Estoque == 0);
        Assert.Contains(ChatbotSeedDados.Livros, l => !l.Ativo);
    }

    [Fact]
    public void Clientes_TemCodigosUnicosEComprasDeLivrosQueExistem()
    {
        var codigos = ChatbotSeedDados.Clientes.Select(c => c.Codigo).ToList();
        Assert.Equal(codigos.Count, codigos.Distinct().Count());

        var titulos = ChatbotSeedDados.Livros.Select(l => l.Titulo).ToHashSet();
        foreach (var cliente in ChatbotSeedDados.Clientes)
        {
            Assert.All(cliente.Compras, c => Assert.Contains(c.Titulo, titulos));
            Assert.All(cliente.Compras, c => Assert.True(DateOnly.TryParseExact(c.Data, "yyyy-MM-dd", out _), c.Data));
        }
    }

    [Fact]
    public void Clientes_PreferenciasUsamCategoriasEAutoresDoCatalogo()
    {
        var categorias = ChatbotSeedDados.Livros.Select(l => l.Categoria).ToHashSet();
        var autores = ChatbotSeedDados.Livros.Select(l => l.Autor).ToHashSet();
        foreach (var cliente in ChatbotSeedDados.Clientes)
        {
            Assert.All(cliente.Categorias, c => Assert.Contains(c, categorias));
            Assert.All(cliente.Autores, a => Assert.Contains(a, autores));
        }
    }

    [Fact]
    public void ClientesDaApresentacao_TemGostosEHistoricosDistintos()
    {
        var ana = ChatbotSeedDados.Clientes.Single(c => c.Codigo == "S001");
        var bruno = ChatbotSeedDados.Clientes.Single(c => c.Codigo == "S002");

        Assert.Empty(ana.Categorias.Intersect(bruno.Categorias));
        Assert.Empty(ana.Compras.Select(c => c.Titulo).Intersect(bruno.Compras.Select(c => c.Titulo)));
        Assert.True(ana.Compras.Length >= 3 && bruno.Compras.Length >= 3);
        Assert.Equal(new[] { "S001", "S002" }, ChatbotSeedDados.ClientesDaApresentacao);
    }

    [Fact]
    public void Clientes_IncluemUmClienteNovoSemCompras()
    {
        Assert.Contains(ChatbotSeedDados.Clientes, c => c.Compras.Length == 0 && c.Categorias.Length > 0);
    }

    // ---------- Seeder ----------

    [Fact]
    public async Task Seeder_CriaOCatalogoOsClientesAsPreferenciasEOsPedidos()
    {
        var db = NovoBanco();

        var r = await new ChatbotSeeder(db).ExecutarAsync();

        Assert.Equal(ChatbotSeedDados.Livros.Count, r.LivrosCriados);
        Assert.Equal(ChatbotSeedDados.Clientes.Count, r.ClientesCriados);
        Assert.Equal(ChatbotSeedDados.Clientes.Sum(c => c.Compras.Length), r.PedidosCriados);
        Assert.Equal(r.PedidosCriados, db.Pedidos.Count(p => p.Status == StatusPedido.Entregue));
        Assert.Equal(
            ChatbotSeedDados.Clientes.Sum(c => c.Categorias.Length + c.Autores.Length),
            db.PreferenciasCliente.Count());
    }

    [Fact]
    public async Task Seeder_PodeSerExecutadoDuasVezesSemDuplicar()
    {
        var db = NovoBanco();
        var seeder = new ChatbotSeeder(db);

        await seeder.ExecutarAsync();
        var segunda = await seeder.ExecutarAsync();

        Assert.Equal(new SeedResultado(0, 0, 0), segunda);
        Assert.Equal(ChatbotSeedDados.Livros.Count, db.Livros.Count());
        Assert.Equal(ChatbotSeedDados.Clientes.Count, db.Clientes.Count());
    }

    [Fact]
    public async Task Seeder_NaoDuplicaLivroQueJaExisteNoCatalogo()
    {
        var db = NovoBanco();
        db.Livros.Add(new Livro { Codigo = "L-ORIGINAL", Titulo = "O Hobbit", Autor = "J.R.R. Tolkien", Categoria = "Fantasia", NumeroPaginas = 310, Ativo = true, QuantidadeEstoque = 5, PrecoVenda = 40m });
        db.SaveChanges();

        var r = await new ChatbotSeeder(db).ExecutarAsync();

        Assert.Equal(ChatbotSeedDados.Livros.Count - 1, r.LivrosCriados);
        Assert.Single(db.Livros.Where(l => l.Titulo == "O Hobbit"));
    }
}
