using Entrelinhas.Api.Data;
using Entrelinhas.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Entrelinhas.Api.Services.Chatbot;

public sealed record CompraHistorico(LivroResumo Livro, DateTime DataCompra);

// Tudo o que o PromptBuilder precisa para montar o contexto do modelo
public sealed record ResultadoSelecao(
    IReadOnlyList<LivroResumo> Candidatos,
    IReadOnlyList<LivroResumo> Citados,
    IReadOnlyList<CompraHistorico> Historico,
    IReadOnlyList<PreferenciaCliente> Preferencias,
    IReadOnlyList<LivroResumo> Catalogo);

// Lê o banco e delega a escolha às funções puras de SelecaoLivros.
public class CandidatosService
{
    private readonly ApplicationDbContext _db;

    public CandidatosService(ApplicationDbContext db) => _db = db;

    // livrosRecentes (opcional): livros das últimas respostas, que saem dos recomendáveis num pedido de variação
    public async Task<ResultadoSelecao> SelecionarAsync(int clienteId, string pergunta, CancellationToken ct = default,
        IReadOnlyCollection<int>? livrosRecentes = null)
    {
        // Pedidos que contam como compra: aprovados em diante (reprovados e em processamento não)
        var statusCompra = new[]
        {
            StatusPedido.Aprovada, StatusPedido.EmTransporte, StatusPedido.Entregue,
            StatusPedido.EmTroca, StatusPedido.TrocaAutorizada
        };

        var catalogo = await _db.Livros.AsNoTracking()
            .Select(l => new LivroResumo(l.Id, l.Titulo, l.Autor, l.Categoria, l.NumeroPaginas, l.Sinopse,
                l.Ativo && l.QuantidadeEstoque > 0))
            .ToListAsync(ct);

        var compras = await _db.Pedidos.AsNoTracking()
            .Where(p => p.ClienteId == clienteId && statusCompra.Contains(p.Status))
            .SelectMany(p => p.Itens.Select(i => new { i.LivroId, p.DataCriacao }))
            .ToListAsync(ct);

        var vendidos = await _db.Pedidos.AsNoTracking()
            .Where(p => statusCompra.Contains(p.Status))
            .SelectMany(p => p.Itens)
            .GroupBy(i => i.LivroId)
            .Select(g => new { LivroId = g.Key, Total = g.Sum(i => i.Quantidade) })
            .ToDictionaryAsync(x => x.LivroId, x => x.Total, ct);

        var preferencias = await _db.PreferenciasCliente.AsNoTracking()
            .Where(p => p.ClienteId == clienteId)
            .ToListAsync(ct);

        var porId = catalogo.ToDictionary(l => l.Id);

        // Um livro comprado mais de uma vez aparece uma só vez, com a data da compra mais recente
        var historico = compras
            .Where(c => porId.ContainsKey(c.LivroId))
            .GroupBy(c => c.LivroId)
            .Select(g => new CompraHistorico(porId[g.Key], g.Max(c => c.DataCriacao)))
            .OrderByDescending(h => h.DataCompra)
            .ToList();

        var idsComprados = historico.Select(h => h.Livro.Id).ToHashSet();
        var perfil = PerfilLeitor.Criar(preferencias, historico.Select(h => h.Livro));

        return new ResultadoSelecao(
            SelecaoLivros.SelecionarRecomendaveisComVariacao(catalogo, idsComprados, pergunta, perfil, vendidos, livrosRecentes),
            SelecaoLivros.BuscarCitados(catalogo, pergunta),
            historico,
            preferencias,
            catalogo);
    }
}
