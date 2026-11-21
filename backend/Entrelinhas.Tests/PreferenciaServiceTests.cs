using System.Globalization;
using Entrelinhas.Api.Data;
using Entrelinhas.Api.DTOs;
using Entrelinhas.Api.Exceptions;
using Entrelinhas.Api.Models;
using Entrelinhas.Api.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Entrelinhas.Tests;

public class PreferenciaServiceTests
{
    private const int ClienteAtivo = 1;
    private const int OutroCliente = 2;
    private const int ClienteInativo = 3;

    private static int _proximoLivro;

    private static Livro NovoLivro(string categoria, string autor, bool ativo = true)
    {
        var id = Interlocked.Increment(ref _proximoLivro);
        return new Livro
        {
            Codigo = $"L{id}", Titulo = $"Livro {id}", Autor = autor, Categoria = categoria,
            NumeroPaginas = 100, Ativo = ativo, QuantidadeEstoque = 5, PrecoVenda = 30m
        };
    }

    // Catálogo com 6 categorias e 6 autores ativos (para testar o limite de 5) e um livro inativo
    // com categoria e autor que só existem nele
    private static (PreferenciaService Servico, ApplicationDbContext Db) Criar()
    {
        var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

        db.Clientes.AddRange(
            new Cliente { Id = ClienteAtivo, Codigo = "C001", Nome = "Cliente", Ativo = true },
            new Cliente { Id = OutroCliente, Codigo = "C002", Nome = "Outro", Ativo = true },
            new Cliente { Id = ClienteInativo, Codigo = "C003", Nome = "Inativo", Ativo = false });

        db.Livros.AddRange(
            NovoLivro("Fantasia", "J.R.R. Tolkien"),
            NovoLivro("Fantasia", "J.R.R. Tolkien"),            // repetido de propósito
            NovoLivro("Ficção Científica", "Isaac Asimov"),
            NovoLivro("Terror", "Stephen King"),
            NovoLivro("Romance", "Jane Austen"),
            NovoLivro("Policial", "Agatha Christie"),
            NovoLivro("Autoajuda", "Ágata Ávila"),
            NovoLivro("Culinária", "Autor Inativo", ativo: false));
        db.SaveChanges();

        return (new PreferenciaService(db), db);
    }

    private static PreferenciaCreateDto Dto(string tipo, string valor, string origem = "Perfil") =>
        new() { Tipo = tipo, Valor = valor, Origem = origem };

    // ---------- POST ----------

    [Fact]
    public async Task Adicionar_CategoriaValida()
    {
        var (servico, db) = Criar();

        var r = await servico.AdicionarAsync(ClienteAtivo, Dto("Categoria", "Fantasia"));

        Assert.Equal("Categoria", r.Tipo);
        Assert.Equal("Fantasia", r.Valor);
        Assert.Equal("Perfil", r.Origem);
        Assert.Single(db.PreferenciasCliente.ToList());
    }

    [Fact]
    public async Task Adicionar_AutorValidoComOrigemConversa()
    {
        var (servico, _) = Criar();

        var r = await servico.AdicionarAsync(ClienteAtivo, Dto("Autor", "Stephen King", "Conversa"));

        Assert.Equal("Autor", r.Tipo);
        Assert.Equal("Stephen King", r.Valor);
        Assert.Equal("Conversa", r.Origem);
    }

    [Theory]
    [InlineData("Categoria", "Culinária Molecular", "Categoria não encontrada no catálogo.")]
    [InlineData("Autor", "Autor Que Não Existe", "Autor não encontrado no catálogo.")]
    public async Task Adicionar_ValorInexistenteNoCatalogo(string tipo, string valor, string mensagem)
    {
        var (servico, _) = Criar();

        var ex = await Assert.ThrowsAsync<ValidacaoException>(() => servico.AdicionarAsync(ClienteAtivo, Dto(tipo, valor)));
        Assert.Equal(mensagem, ex.Message);
    }

    [Theory]
    [InlineData("Categoria", "Culinária")]       // só existe num livro inativo
    [InlineData("Autor", "Autor Inativo")]
    public async Task Adicionar_ValorQueSoExisteEmLivroInativoEhRecusado(string tipo, string valor)
    {
        var (servico, _) = Criar();

        await Assert.ThrowsAsync<ValidacaoException>(() => servico.AdicionarAsync(ClienteAtivo, Dto(tipo, valor)));
    }

    [Theory]
    [InlineData("Categoria", "  ficcao CIENTIFICA!  ", "Ficção Científica")]
    [InlineData("Autor", "j r r TOLKIEN", "J.R.R. Tolkien")]   // pontuação vira espaço (TextoNormalizador)
    [InlineData("Autor", "agata avila", "Ágata Ávila")]
    public async Task Adicionar_GravaOValorCanonicoDoCatalogo(string tipo, string digitado, string canonico)
    {
        var (servico, db) = Criar();

        var r = await servico.AdicionarAsync(ClienteAtivo, Dto(tipo, digitado));

        Assert.Equal(canonico, r.Valor);
        Assert.Equal(canonico, db.PreferenciasCliente.Single().Valor);
    }

    [Fact]
    public async Task Adicionar_DuplicadoEhIdempotenteENaoTrocaAOrigem()
    {
        var (servico, db) = Criar();

        var primeira = await servico.AdicionarAsync(ClienteAtivo, Dto("Categoria", "Terror", "Perfil"));
        var segunda = await servico.AdicionarAsync(ClienteAtivo, Dto("Categoria", "TERROR", "Conversa"));

        Assert.Equal(primeira.Id, segunda.Id);
        Assert.Equal("Perfil", segunda.Origem);
        Assert.Single(db.PreferenciasCliente.ToList());
    }

    [Theory]
    [InlineData("Categoria", new[] { "Fantasia", "Ficção Científica", "Terror", "Romance", "Policial" }, "Autoajuda", "categorias")]
    [InlineData("Autor", new[] { "J.R.R. Tolkien", "Isaac Asimov", "Stephen King", "Jane Austen", "Agatha Christie" }, "Ágata Ávila", "autores")]
    public async Task Adicionar_LimiteDeCincoPorTipo(string tipo, string[] cinco, string sexto, string palavra)
    {
        var (servico, db) = Criar();
        foreach (var valor in cinco) await servico.AdicionarAsync(ClienteAtivo, Dto(tipo, valor));

        var ex = await Assert.ThrowsAsync<ValidacaoException>(() => servico.AdicionarAsync(ClienteAtivo, Dto(tipo, sexto)));

        Assert.Contains($"5 {palavra}", ex.Message);
        Assert.Equal(5, db.PreferenciasCliente.Count());
    }

    [Fact]
    public async Task Adicionar_LimiteDeUmTipoNaoBloqueiaOOutro()
    {
        var (servico, _) = Criar();
        foreach (var c in new[] { "Fantasia", "Ficção Científica", "Terror", "Romance", "Policial" })
            await servico.AdicionarAsync(ClienteAtivo, Dto("Categoria", c));

        var r = await servico.AdicionarAsync(ClienteAtivo, Dto("Autor", "Stephen King"));

        Assert.Equal("Stephen King", r.Valor);
    }

    [Fact]
    public async Task Adicionar_JaExistenteNoLimiteContinuaIdempotente()
    {
        var (servico, _) = Criar();
        foreach (var c in new[] { "Fantasia", "Ficção Científica", "Terror", "Romance", "Policial" })
            await servico.AdicionarAsync(ClienteAtivo, Dto("Categoria", c));

        var r = await servico.AdicionarAsync(ClienteAtivo, Dto("Categoria", "terror"));

        Assert.Equal("Terror", r.Valor);
    }

    [Theory]
    [InlineData("Genero", "Fantasia", "Perfil")]
    [InlineData("0", "Fantasia", "Perfil")]
    [InlineData("Categoria", "   ", "Perfil")]
    [InlineData("Categoria", "Fantasia", "Adivinhada")]
    public async Task Adicionar_TipoValorOuOrigemInvalidos(string tipo, string valor, string origem)
    {
        var (servico, _) = Criar();

        await Assert.ThrowsAsync<ValidacaoException>(() => servico.AdicionarAsync(ClienteAtivo, Dto(tipo, valor, origem)));
    }

    [Theory]
    [InlineData(ClienteInativo)]
    [InlineData(999)]
    public async Task Adicionar_ClienteInativoOuInexistente(int clienteId)
    {
        var (servico, _) = Criar();

        await Assert.ThrowsAsync<KeyNotFoundException>(() => servico.AdicionarAsync(clienteId, Dto("Categoria", "Fantasia")));
    }

    // ---------- GET ----------

    [Fact]
    public async Task Listar_CategoriasPrimeiroDepoisAutores()
    {
        var (servico, _) = Criar();
        await servico.AdicionarAsync(ClienteAtivo, Dto("Autor", "Stephen King"));
        await servico.AdicionarAsync(ClienteAtivo, Dto("Categoria", "Terror"));
        await servico.AdicionarAsync(ClienteAtivo, Dto("Categoria", "Fantasia"));
        await servico.AdicionarAsync(OutroCliente, Dto("Categoria", "Romance"));

        var lista = await servico.ListarAsync(ClienteAtivo);

        Assert.Equal(new[] { "Categoria:Fantasia", "Categoria:Terror", "Autor:Stephen King" }, lista.Select(p => $"{p.Tipo}:{p.Valor}"));
    }

    [Theory]
    [InlineData(ClienteInativo)]
    [InlineData(999)]
    public async Task Listar_ClienteInativoOuInexistente(int clienteId)
    {
        var (servico, _) = Criar();

        await Assert.ThrowsAsync<KeyNotFoundException>(() => servico.ListarAsync(clienteId));
    }

    // ---------- DELETE ----------

    [Fact]
    public async Task Remover_DoProprioCliente()
    {
        var (servico, db) = Criar();
        var p = await servico.AdicionarAsync(ClienteAtivo, Dto("Categoria", "Fantasia"));

        await servico.RemoverAsync(ClienteAtivo, p.Id);

        Assert.Empty(db.PreferenciasCliente.ToList());
    }

    [Fact]
    public async Task Remover_DeOutroClienteDa404ENaoApaga()
    {
        var (servico, db) = Criar();
        var p = await servico.AdicionarAsync(ClienteAtivo, Dto("Categoria", "Fantasia"));

        await Assert.ThrowsAsync<KeyNotFoundException>(() => servico.RemoverAsync(OutroCliente, p.Id));
        Assert.Single(db.PreferenciasCliente.ToList());
    }

    [Fact]
    public async Task Remover_Inexistente()
    {
        var (servico, _) = Criar();

        await Assert.ThrowsAsync<KeyNotFoundException>(() => servico.RemoverAsync(ClienteAtivo, 999));
    }

    // ---------- Opções ----------

    [Fact]
    public async Task Opcoes_SoLivrosAtivosSemRepeticaoEOrdenadas()
    {
        var (servico, _) = Criar();
        var ordem = StringComparer.Create(new CultureInfo("pt-BR"), ignoreCase: false);

        var r = await servico.OpcoesAsync();

        Assert.DoesNotContain("Culinária", r.Categorias);
        Assert.DoesNotContain("Autor Inativo", r.Autores);
        Assert.Equal(r.Categorias.Distinct().Count(), r.Categorias.Count);
        Assert.Equal(r.Autores.Distinct().Count(), r.Autores.Count);
        Assert.Equal(r.Categorias.OrderBy(c => c, ordem), r.Categorias);
        Assert.Equal(r.Autores.OrderBy(a => a, ordem), r.Autores);
        Assert.Equal(6, r.Categorias.Count);
        Assert.Equal(6, r.Autores.Count);
        Assert.Equal("Ágata Ávila", r.Autores[0]); // acento junto da letra base, não no fim
    }
}
