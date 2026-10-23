namespace Entrelinhas.Api.DTOs;

public record LivroCreateDto
{
    public string Autor { get; init; } = string.Empty;
    public string Categoria { get; init; } = string.Empty;
    public int Ano { get; init; }
    public string Titulo { get; init; } = string.Empty;
    public string Editora { get; init; } = string.Empty;
    public string Edicao { get; init; } = string.Empty;
    public string Isbn { get; init; } = string.Empty;
    public int NumeroPaginas { get; init; }
    public string Sinopse { get; init; } = string.Empty;
    public decimal Altura { get; init; }
    public decimal Largura { get; init; }
    public decimal Peso { get; init; }
    public decimal Profundidade { get; init; }
    public int GrupoPrecificacaoId { get; init; }
    public string CodigoBarras { get; init; } = string.Empty;
}

public record EntradaEstoqueDto
{
    public int Quantidade { get; init; }
    public decimal ValorCusto { get; init; }
    public string Fornecedor { get; init; } = string.Empty;
    public DateOnly DataEntrada { get; init; }
}

public record LivroResponseDto
{
    public int Id { get; init; }
    public string Codigo { get; init; } = string.Empty;
    public string Autor { get; init; } = string.Empty;
    public string Categoria { get; init; } = string.Empty;
    public int Ano { get; init; }
    public string Titulo { get; init; } = string.Empty;
    public string Editora { get; init; } = string.Empty;
    public string Edicao { get; init; } = string.Empty;
    public string Isbn { get; init; } = string.Empty;
    public int NumeroPaginas { get; init; }
    public string Sinopse { get; init; } = string.Empty;
    public decimal Altura { get; init; }
    public decimal Largura { get; init; }
    public decimal Peso { get; init; }
    public decimal Profundidade { get; init; }
    public int GrupoPrecificacaoId { get; init; }
    public string CodigoBarras { get; init; } = string.Empty;
    public bool Ativo { get; init; }
    public int QuantidadeEstoque { get; init; }    // estoque físico
    public int QuantidadeDisponivel { get; init; } // descontados bloqueios em carrinhos e pedidos EM PROCESSAMENTO (RN0044)
    public decimal PrecoVenda { get; init; }
}