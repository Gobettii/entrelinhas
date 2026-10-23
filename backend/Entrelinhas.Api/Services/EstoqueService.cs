using Microsoft.EntityFrameworkCore;
using Entrelinhas.Api.Data;
using Entrelinhas.Api.Models;

namespace Entrelinhas.Api.Services;

public interface IEstoqueService
{
    Task<Dictionary<int, int>> DisponivelAsync(IEnumerable<int> livroIds, int? clienteIdIgnorado = null);
}

// Estoque disponível = estoque - itens em carrinhos ativos (RN0044) - itens de pedidos EM PROCESSAMENTO (RN0028).
// O carrinho do próprio cliente (clienteIdIgnorado) não conta contra ele.
public class EstoqueService : IEstoqueService
{
    private readonly ApplicationDbContext _context;

    public EstoqueService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Dictionary<int, int>> DisponivelAsync(IEnumerable<int> livroIds, int? clienteIdIgnorado = null)
    {
        var ids = livroIds.Distinct().ToList();
        var agora = DateTime.UtcNow;

        var estoque = await _context.Livros
            .Where(l => ids.Contains(l.Id))
            .ToDictionaryAsync(l => l.Id, l => l.QuantidadeEstoque);

        var emProcessamento = await (
                from i in _context.ItensPedido
                join p in _context.Pedidos on i.PedidoId equals p.Id
                where p.Status == StatusPedido.EmProcessamento && ids.Contains(i.LivroId)
                group i by i.LivroId into g
                select new { LivroId = g.Key, Quantidade = g.Sum(x => x.Quantidade) })
            .ToDictionaryAsync(r => r.LivroId, r => r.Quantidade);

        var emCarrinhos = await _context.ItensCarrinho
            .Where(c => ids.Contains(c.LivroId) && c.ExpiraEm > agora &&
                        (clienteIdIgnorado == null || c.ClienteId != clienteIdIgnorado))
            .GroupBy(c => c.LivroId)
            .Select(g => new { LivroId = g.Key, Quantidade = g.Sum(c => c.Quantidade) })
            .ToDictionaryAsync(r => r.LivroId, r => r.Quantidade);

        return estoque.ToDictionary(
            e => e.Key,
            e => Math.Max(0, e.Value - emProcessamento.GetValueOrDefault(e.Key) - emCarrinhos.GetValueOrDefault(e.Key)));
    }
}
