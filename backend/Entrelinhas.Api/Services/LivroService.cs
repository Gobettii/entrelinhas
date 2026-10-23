using Microsoft.EntityFrameworkCore;
using Entrelinhas.Api.Data;
using Entrelinhas.Api.DTOs;
using Entrelinhas.Api.Exceptions;
using Entrelinhas.Api.Models;

namespace Entrelinhas.Api.Services;

public interface ILivroService
{
    Task<LivroResponseDto> CriarAsync(LivroCreateDto dto);
    Task<List<LivroResponseDto>> ConsultarAsync(int? clienteId = null);
    Task<LivroResponseDto?> ObterPorIdAsync(int id, int? clienteId = null);
    Task<LivroResponseDto> RegistrarEntradaAsync(int livroId, EntradaEstoqueDto dto);
}

public class LivroService : ILivroService
{
    private readonly ApplicationDbContext _context;
    private readonly IEstoqueService _estoque;

    public LivroService(ApplicationDbContext context, IEstoqueService estoque)
    {
        _context = context;
        _estoque = estoque;
    }

    // RF0011 / RN0011 - dados obrigatórios do livro
    public async Task<LivroResponseDto> CriarAsync(LivroCreateDto dto)
    {
        var erros = new List<string>();
        void Obrigatorio(string valor, string campo)
        {
            if (string.IsNullOrWhiteSpace(valor)) erros.Add($"{campo} é obrigatório.");
        }

        Obrigatorio(dto.Autor, "Autor");
        Obrigatorio(dto.Categoria, "Categoria");
        Obrigatorio(dto.Titulo, "Título");
        Obrigatorio(dto.Editora, "Editora");
        Obrigatorio(dto.Edicao, "Edição");
        Obrigatorio(dto.Isbn, "ISBN");
        Obrigatorio(dto.Sinopse, "Sinopse");
        Obrigatorio(dto.CodigoBarras, "Código de barras");
        if (dto.Ano <= 0) erros.Add("Ano é obrigatório.");
        if (dto.NumeroPaginas <= 0) erros.Add("Número de páginas é obrigatório.");
        if (dto.Altura <= 0 || dto.Largura <= 0 || dto.Peso <= 0 || dto.Profundidade <= 0)
            erros.Add("As dimensões (altura, largura, peso e profundidade) são obrigatórias.");
        if (!await _context.GruposPrecificacao.AnyAsync(g => g.Id == dto.GrupoPrecificacaoId))
            erros.Add("Grupo de precificação é obrigatório e deve existir.");

        if (erros.Count > 0)
        {
            throw new ValidacaoException(string.Join(" ", erros));
        }

        var livro = new Livro
        {
            Codigo = "LIV-" + Guid.NewGuid().ToString("N")[..8].ToUpper(), // RNF0021
            Autor = dto.Autor,
            Categoria = dto.Categoria,
            Ano = dto.Ano,
            Titulo = dto.Titulo,
            Editora = dto.Editora,
            Edicao = dto.Edicao,
            Isbn = dto.Isbn,
            NumeroPaginas = dto.NumeroPaginas,
            Sinopse = dto.Sinopse,
            Altura = dto.Altura,
            Largura = dto.Largura,
            Peso = dto.Peso,
            Profundidade = dto.Profundidade,
            GrupoPrecificacaoId = dto.GrupoPrecificacaoId,
            CodigoBarras = dto.CodigoBarras,
            Ativo = true
        };

        _context.Livros.Add(livro);
        await _context.SaveChangesAsync();
        return ParaDto(livro);
    }

    // clienteId: o carrinho do próprio cliente não reduz a quantidade disponível para ele
    public async Task<List<LivroResponseDto>> ConsultarAsync(int? clienteId = null)
    {
        var livros = await _context.Livros.OrderBy(l => l.Titulo).ToListAsync();
        var disponivel = await _estoque.DisponivelAsync(livros.Select(l => l.Id), clienteId);
        return livros.Select(l => ParaDto(l, disponivel.GetValueOrDefault(l.Id))).ToList();
    }

    public async Task<LivroResponseDto?> ObterPorIdAsync(int id, int? clienteId = null)
    {
        var livro = await _context.Livros.FindAsync(id);
        if (livro == null) return null;
        var disponivel = await _estoque.DisponivelAsync([livro.Id], clienteId);
        return ParaDto(livro, disponivel.GetValueOrDefault(livro.Id));
    }

    // RF0051 / RN0050 / RN0061 / RN0062 / RF0052 / RN0051
    public async Task<LivroResponseDto> RegistrarEntradaAsync(int livroId, EntradaEstoqueDto dto)
    {
        var livro = await _context.Livros
            .Include(l => l.GrupoPrecificacao)
            .FirstOrDefaultAsync(l => l.Id == livroId)
            ?? throw new ValidacaoException("Livro não encontrado.");

        if (dto.Quantidade <= 0)
            throw new ValidacaoException("A quantidade da entrada em estoque deve ser maior que zero.");
        if (dto.ValorCusto <= 0)
            throw new ValidacaoException("O valor de custo é obrigatório.");
        if (string.IsNullOrWhiteSpace(dto.Fornecedor))
            throw new ValidacaoException("O fornecedor é obrigatório.");
        if (dto.DataEntrada == default)
            throw new ValidacaoException("A data de entrada é obrigatória.");

        _context.EntradasEstoque.Add(new EntradaEstoque
        {
            LivroId = livro.Id,
            Quantidade = dto.Quantidade,
            ValorCusto = dto.ValorCusto,
            Fornecedor = dto.Fornecedor,
            DataEntrada = dto.DataEntrada
        });

        livro.QuantidadeEstoque += dto.Quantidade;

        // RN0051: custos diferentes -> todos os itens usam o maior custo
        livro.ValorCustoMaximo = Math.Max(livro.ValorCustoMaximo, dto.ValorCusto);
        // RF0052: venda = custo + margem do grupo de precificação
        var margem = livro.GrupoPrecificacao!.MargemPercentual;
        livro.PrecoVenda = Math.Round(livro.ValorCustoMaximo * (1 + margem / 100m), 2);

        await _context.SaveChangesAsync();
        var disponivel = await _estoque.DisponivelAsync([livro.Id]);
        return ParaDto(livro, disponivel.GetValueOrDefault(livro.Id));
    }

    // Livro recém-cadastrado: sem estoque e sem bloqueios
    private static LivroResponseDto ParaDto(Livro l) => ParaDto(l, l.QuantidadeEstoque);

    private static LivroResponseDto ParaDto(Livro l, int quantidadeDisponivel) => new()
    {
        Id = l.Id,
        Codigo = l.Codigo,
        Autor = l.Autor,
        Categoria = l.Categoria,
        Ano = l.Ano,
        Titulo = l.Titulo,
        Editora = l.Editora,
        Edicao = l.Edicao,
        Isbn = l.Isbn,
        NumeroPaginas = l.NumeroPaginas,
        Sinopse = l.Sinopse,
        Altura = l.Altura,
        Largura = l.Largura,
        Peso = l.Peso,
        Profundidade = l.Profundidade,
        GrupoPrecificacaoId = l.GrupoPrecificacaoId,
        CodigoBarras = l.CodigoBarras,
        Ativo = l.Ativo,
        QuantidadeEstoque = l.QuantidadeEstoque,
        QuantidadeDisponivel = quantidadeDisponivel,
        PrecoVenda = l.PrecoVenda
    };
}