using Entrelinhas.Api.Services.Chatbot;
using Xunit;

namespace Entrelinhas.Tests;

public class MascaradorDadosTests
{
    [Fact]
    public void Mascara_Email()
    {
        var r = MascaradorDados.Mascarar("me escreve em joao.silva@email.com ok");
        Assert.Equal("me escreve em [DADO REMOVIDO] ok", r.Texto);
        Assert.Equal(1, r.Ocorrencias);
    }

    [Theory]
    [InlineData("meu cpf é 123.456.789-09 certo")]
    [InlineData("meu cpf é 12345678909 certo")]
    public void Mascara_Cpf(string entrada)
    {
        var r = MascaradorDados.Mascarar(entrada);
        Assert.Equal("meu cpf é [DADO REMOVIDO] certo", r.Texto);
        Assert.Equal(1, r.Ocorrencias);
    }

    [Theory]
    [InlineData("liga em (11) 91234-5678 por favor")]
    [InlineData("liga em 11 91234 5678 por favor")]
    public void Mascara_Telefone(string entrada)
    {
        var r = MascaradorDados.Mascarar(entrada);
        Assert.Equal("liga em [DADO REMOVIDO] por favor", r.Texto);
        Assert.Equal(1, r.Ocorrencias);
    }

    [Fact]
    public void Mascara_NumeroDeCartao()
    {
        var r = MascaradorDados.Mascarar("cartão 4111 1111 1111 1111 vence logo");
        Assert.Equal("cartão [DADO REMOVIDO] vence logo", r.Texto);
        Assert.Equal(1, r.Ocorrencias);
    }

    [Fact]
    public void Mascara_Cep()
    {
        var r = MascaradorDados.Mascarar("moro no cep 01310-100 mesmo");
        Assert.Equal("moro no cep [DADO REMOVIDO] mesmo", r.Texto);
        Assert.Equal(1, r.Ocorrencias);
    }

    [Fact]
    public void ContaVariasOcorrencias()
    {
        var r = MascaradorDados.Mascarar("cpf 123.456.789-09 e email a@b.com");
        Assert.Equal(2, r.Ocorrencias);
        Assert.DoesNotContain("123.456", r.Texto);
        Assert.DoesNotContain("a@b.com", r.Texto);
    }

    [Fact]
    public void NaoMexeEmPerguntaNormal()
    {
        const string pergunta = "Quero um livro de terror com menos de 200 páginas, tipo 1984, comprado em 2026-10-05";
        var r = MascaradorDados.Mascarar(pergunta);
        Assert.Equal(pergunta, r.Texto);
        Assert.Equal(0, r.Ocorrencias);
    }

    [Fact]
    public void TextoVazioOuNuloNaoQuebra()
    {
        Assert.Equal(string.Empty, MascaradorDados.Mascarar(null).Texto);
        Assert.Equal(string.Empty, MascaradorDados.Mascarar("").Texto);
    }
}
