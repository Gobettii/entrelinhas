namespace Entrelinhas.Api.Models;

public class GrupoPrecificacao
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public decimal MargemPercentual { get; set; }
}

public class Livro
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Autor { get; set; } = string.Empty;
    public string Categoria { get; set; } = string.Empty;
    public int Ano { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string Editora { get; set; } = string.Empty;
    public string Edicao { get; set; } = string.Empty;
    public string Isbn { get; set; } = string.Empty;
    public int NumeroPaginas { get; set; }
    public string Sinopse { get; set; } = string.Empty;
    public decimal Altura { get; set; }
    public decimal Largura { get; set; }
    public decimal Peso { get; set; }
    public decimal Profundidade { get; set; }
    public int GrupoPrecificacaoId { get; set; }
    public GrupoPrecificacao? GrupoPrecificacao { get; set; }
    public string CodigoBarras { get; set; } = string.Empty;
    public bool Ativo { get; set; } = true;

    public int QuantidadeEstoque { get; set; }
    public decimal ValorCustoMaximo { get; set; }
    public decimal PrecoVenda { get; set; }
}

public class EntradaEstoque
{
    public int Id { get; set; }
    public int LivroId { get; set; }
    public Livro? Livro { get; set; }
    public int Quantidade { get; set; }
    public decimal ValorCusto { get; set; }
    public string Fornecedor { get; set; } = string.Empty;
    public DateOnly DataEntrada { get; set; }
}