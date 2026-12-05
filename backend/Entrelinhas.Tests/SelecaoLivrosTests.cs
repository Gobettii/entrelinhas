using Entrelinhas.Api.Models;
using Entrelinhas.Api.Services.Chatbot;
using Xunit;

namespace Entrelinhas.Tests;

public class SelecaoLivrosTests
{
    private static LivroResumo L(int id, string titulo, string autor, string categoria, bool disponivel = true) =>
        new(id, titulo, autor, categoria, 300, "Sinopse", disponivel);

    private static readonly List<LivroResumo> Catalogo = new()
    {
        L(1, "O Hobbit", "J.R.R. Tolkien", "Fantasia"),
        L(2, "A Sociedade do Anel", "J.R.R. Tolkien", "Fantasia"),
        L(3, "It", "Stephen King", "Terror"),
        L(4, "O Iluminado", "Stephen King", "Terror"),
        L(5, "Drácula", "Bram Stoker", "Terror"),
        L(6, "Neuromancer", "William Gibson", "Ficção Científica"),
        L(7, "Duna", "Frank Herbert", "Ficção Científica"),
        L(8, "Dom Casmurro", "Machado de Assis", "Romance"),
    };

    private static readonly IReadOnlySet<int> NenhumComprado = new HashSet<int>();
    private static readonly IReadOnlyDictionary<int, int> NenhumaVenda = new Dictionary<int, int>();
    private static PerfilLeitor PerfilVazio() => PerfilLeitor.Criar(Array.Empty<PreferenciaCliente>(), Array.Empty<LivroResumo>());

    private static PerfilLeitor PerfilComPreferencia(TipoPreferencia tipo, string valor) =>
        PerfilLeitor.Criar(new[] { new PreferenciaCliente { Tipo = tipo, Valor = valor } }, Array.Empty<LivroResumo>());

    // ---------- Normalização ----------

    [Fact]
    public void Normalizar_RemoveAcentoPontuacaoEMaiuscula()
    {
        Assert.Equal("ficcao cientifica", TextoNormalizador.Normalizar("  Ficção Científica! "));
    }

    [Fact]
    public void ContemFrase_ExigePalavraInteira()
    {
        Assert.False(TextoNormalizador.ContemFrase("quero uma panela", "anel"));
        Assert.True(TextoNormalizador.ContemFrase("quero o anel", "anel"));
    }

    // ---------- 4.1 Livros citados ----------

    [Fact]
    public void BuscarCitados_AchaPeloTituloSemAcentoEMaiuscula()
    {
        var r = SelecaoLivros.BuscarCitados(Catalogo, "QUANTAS PÁGINAS TEM NEUROMANCER?");
        Assert.Equal(new[] { 6 }, r.Select(l => l.Id));
    }

    [Fact]
    public void BuscarCitados_AchaSemOArtigoInicial()
    {
        var r = SelecaoLivros.BuscarCitados(Catalogo, "vocês têm hobbit?");
        Assert.Equal(new[] { 1 }, r.Select(l => l.Id));
    }

    [Fact]
    public void BuscarCitados_LivroInexistenteNaoDevolveNada()
    {
        Assert.Empty(SelecaoLivros.BuscarCitados(Catalogo, "Vocês têm Harry Potter?"));
    }

    [Fact]
    public void BuscarCitados_IncluiLivroIndisponivelInformandoIsso()
    {
        var catalogo = new List<LivroResumo> { L(7, "Duna", "Frank Herbert", "Ficção Científica", disponivel: false) };
        var r = SelecaoLivros.BuscarCitados(catalogo, "tem Duna?");
        Assert.Single(r);
        Assert.False(r[0].Disponivel);
    }

    [Fact]
    public void BuscarCitados_AchaPeloSobrenomeDoAutor()
    {
        var r = SelecaoLivros.BuscarCitados(Catalogo, "o que vocês têm do Tolkien?");
        Assert.Equal(new[] { 1, 2 }, r.Select(l => l.Id));
    }

    [Fact]
    public void BuscarCitados_DevolveNoMaximoTres()
    {
        var r = SelecaoLivros.BuscarCitados(Catalogo, "tolkien e king");
        Assert.Equal(3, r.Count);
    }

    // ---------- 4.2 Recomendáveis ----------

    [Fact]
    public void Recomendaveis_ExcluiInativoSemEstoqueEJaComprado()
    {
        var catalogo = new List<LivroResumo>
        {
            L(1, "O Hobbit", "Tolkien", "Fantasia"),
            L(2, "Livro Sem Estoque", "Autor", "Fantasia", disponivel: false),
            L(3, "Livro Comprado", "Autor", "Fantasia"),
        };
        var comprados = new HashSet<int> { 3 };

        var r = SelecaoLivros.SelecionarRecomendaveis(catalogo, comprados, "me indica algo", PerfilVazio(), NenhumaVenda);

        Assert.Equal(new[] { 1 }, r.Select(l => l.Id));
    }

    [Fact]
    public void Recomendaveis_CategoriaCitadaNaPerguntaVemPrimeiro()
    {
        var perfil = PerfilComPreferencia(TipoPreferencia.Categoria, "Fantasia");

        var r = SelecaoLivros.SelecionarRecomendaveis(Catalogo, NenhumComprado, "quero algo de terror", perfil, NenhumaVenda);

        Assert.Equal(new[] { 3, 4, 5 }, r.Take(3).Select(l => l.Id));   // terror (pergunta)
        Assert.Equal(new[] { 1, 2 }, r.Skip(3).Take(2).Select(l => l.Id)); // fantasia (preferência)
    }

    [Fact]
    public void Recomendaveis_PerguntaSemPalavraReconhecivelUsaOPerfil()
    {
        var perfil = PerfilComPreferencia(TipoPreferencia.Categoria, "Fantasia");

        var r = SelecaoLivros.SelecionarRecomendaveis(Catalogo, NenhumComprado, "me indica um livro", perfil, NenhumaVenda);

        Assert.Equal(new[] { 1, 2 }, r.Take(2).Select(l => l.Id));
    }

    [Fact]
    public void Recomendaveis_HistoricoPesaMaisQueOComplemento()
    {
        var comprado = L(6, "Neuromancer", "William Gibson", "Ficção Científica");
        var perfil = PerfilLeitor.Criar(Array.Empty<PreferenciaCliente>(), new[] { comprado });
        var comprados = new HashSet<int> { 6 };

        var r = SelecaoLivros.SelecionarRecomendaveis(Catalogo, comprados, "me indica algo", perfil, NenhumaVenda);

        Assert.Equal(7, r[0].Id); // Duna: mesma categoria do livro comprado
    }

    [Fact]
    public void Recomendaveis_CriterioDaPerguntaNaoEliminaOutrosCandidatos()
    {
        // "menos de 200 páginas" não filtra: o backend valida os critérios depois, na resposta do modelo
        var r = SelecaoLivros.SelecionarRecomendaveis(
            Catalogo, NenhumComprado, "quero terror com menos de 200 páginas", PerfilVazio(), NenhumaVenda);

        Assert.Equal(8, r.Count);
        Assert.Equal(new[] { 3, 4, 5 }, r.Take(3).Select(l => l.Id));
    }

    [Fact]
    public void Recomendaveis_MaisVendidosDesempatam()
    {
        var vendidos = new Dictionary<int, int> { [8] = 50, [7] = 10 };

        var r = SelecaoLivros.SelecionarRecomendaveis(Catalogo, NenhumComprado, "me indica algo", PerfilVazio(), vendidos);

        Assert.Equal(new[] { 8, 7 }, r.Take(2).Select(l => l.Id));
    }

    [Fact]
    public void Recomendaveis_NuncaPassaDeOitoNemRepete()
    {
        var catalogo = Enumerable.Range(1, 20).Select(i => L(i, $"Livro {i}", "Autor", "Romance")).ToList();

        var r = SelecaoLivros.SelecionarRecomendaveis(catalogo, NenhumComprado, "me indica algo", PerfilVazio(), NenhumaVenda);

        Assert.Equal(8, r.Count);
        Assert.Equal(r.Count, r.Select(l => l.Id).Distinct().Count());
    }

    [Fact]
    public void Recomendaveis_SemNenhumDisponivelDevolveListaVazia()
    {
        var catalogo = new List<LivroResumo> { L(1, "Esgotado", "Autor", "Romance", disponivel: false) };

        var r = SelecaoLivros.SelecionarRecomendaveis(catalogo, NenhumComprado, "me indica algo", PerfilVazio(), NenhumaVenda);

        Assert.Empty(r);
    }
}
