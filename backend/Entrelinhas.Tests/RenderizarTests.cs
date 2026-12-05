using Entrelinhas.Api.Services.Chatbot;
using Xunit;

namespace Entrelinhas.Tests;

// RespostaValidator.Renderizar: título e autor vêm do banco; o autor não se repete se o texto já o cita
public class RenderizarTests
{
    private static LivroResumo L(int id, string titulo, string autor) => new(id, titulo, autor, "Categoria", 100, "Sinopse", true);

    private static readonly Dictionary<int, LivroResumo> Catalogo = new()
    {
        [1] = L(1, "O Hobbit", "J.R.R. Tolkien"),
        [2] = L(2, "A Sociedade do Anel", "J.R.R. Tolkien"),
        [7] = L(7, "Drácula", "Bram Stoker"),
        [15] = L(15, "Duna", "Frank Herbert"),
    };

    private static string R(string resposta) => RespostaValidator.Renderizar(resposta, Catalogo);

    [Fact]
    public void AutorJaCitadoNoTextoRenderizaSoOTitulo()
    {
        Assert.Equal("O autor de Duna é Frank Herbert.", R("O autor de {{livro:15}} é Frank Herbert."));
    }

    [Fact]
    public void SemOAutorNoTextoContinuaTituloDeAutor()
    {
        Assert.Equal("Sugiro Duna, de Frank Herbert, uma ótima leitura.", R("Sugiro {{livro:15}}, uma ótima leitura."));
    }

    [Fact]
    public void DoisMarcadoresComAutoresDiferentesDecidemCadaUm()
    {
        Assert.Equal(
            "Como você gosta de Bram Stoker, sugiro Drácula e também O Hobbit, de J.R.R. Tolkien.",
            R("Como você gosta de Bram Stoker, sugiro {{livro:7}} e também {{livro:1}}."));
    }

    [Theory]
    [InlineData("Como você gosta de J.R.R. Tolkien, sugiro {{livro:2}}.", "Como você gosta de J.R.R. Tolkien, sugiro A Sociedade do Anel.")]
    [InlineData("Como você gosta de j. r. r. TOLKIEN, sugiro {{livro:2}}.", "Como você gosta de j. r. r. TOLKIEN, sugiro A Sociedade do Anel.")]
    public void AutorComPontuacaoEhReconhecido(string resposta, string esperado)
    {
        Assert.Equal(esperado, R(resposta));
    }

    [Fact]
    public void SoOSobrenomeNaoContaComoONomeDoAutor()
    {
        Assert.Equal("Herbert escreveu Duna, de Frank Herbert.", R("Herbert escreveu {{livro:15}}."));
    }

    [Theory]
    [InlineData("{{livro:15}} é ótimo. Leia {{livro:15}} hoje.", "Duna, de Frank Herbert é ótimo. Leia Duna, de Frank Herbert hoje.")]
    [InlineData("{{livro:15}}, de Frank Herbert. Leia {{livro:15}} hoje.", "Duna, de Frank Herbert. Leia Duna hoje.")]
    public void MarcadorRepetidoRenderizaIgualEmTodasAsOcorrencias(string resposta, string esperado)
    {
        Assert.Equal(esperado, R(resposta));
    }

    [Fact]
    public void LivroForaDoCatalogoMantemOMarcador()
    {
        Assert.Equal("Veja {{livro:99}}.", R("Veja {{livro:99}}."));
    }
}
