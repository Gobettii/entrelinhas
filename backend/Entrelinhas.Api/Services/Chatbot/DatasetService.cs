using Entrelinhas.Api.Data;
using Entrelinhas.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Entrelinhas.Api.Services.Chatbot;

// Lê o banco, monta os clientes e chama o gerador (puro) e o exportador.
public class DatasetService
{
    private readonly ApplicationDbContext _db;
    private readonly IConfiguration _config;

    public DatasetService(ApplicationDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    public async Task<ManifestoDataset> GerarAsync(
        string pasta, string prefixoClientes = "S", int semente = 42, int repeticoes = 2, CancellationToken ct = default)
    {
        var statusCompra = new[]
        {
            StatusPedido.Aprovada, StatusPedido.EmTransporte, StatusPedido.Entregue,
            StatusPedido.EmTroca, StatusPedido.TrocaAutorizada
        };

        var catalogo = await _db.Livros.AsNoTracking()
            .Select(l => new LivroResumo(l.Id, l.Titulo, l.Autor, l.Categoria, l.NumeroPaginas, l.Sinopse,
                l.Ativo && l.QuantidadeEstoque > 0))
            .ToListAsync(ct);
        var porId = catalogo.ToDictionary(l => l.Id);

        var clientesDb = await _db.Clientes.AsNoTracking()
            .Where(c => c.Ativo && c.Codigo.StartsWith(prefixoClientes))
            .Select(c => new { c.Id, c.Codigo })
            .ToListAsync(ct);
        var ids = clientesDb.Select(c => c.Id).ToList();

        var preferencias = await _db.PreferenciasCliente.AsNoTracking()
            .Where(p => ids.Contains(p.ClienteId))
            .ToListAsync(ct);

        var compras = await _db.Pedidos.AsNoTracking()
            .Where(p => ids.Contains(p.ClienteId) && statusCompra.Contains(p.Status))
            .SelectMany(p => p.Itens.Select(i => new { p.ClienteId, i.LivroId, p.DataCriacao }))
            .ToListAsync(ct);

        // Popularidade usa todas as vendas da loja
        var vendidos = await _db.Pedidos.AsNoTracking()
            .Where(p => statusCompra.Contains(p.Status))
            .SelectMany(p => p.Itens)
            .GroupBy(i => i.LivroId)
            .Select(g => new { LivroId = g.Key, Total = g.Sum(i => i.Quantidade) })
            .ToDictionaryAsync(x => x.LivroId, x => x.Total, ct);

        var clientes = clientesDb.Select(c => new ClienteTreino(
            c.Codigo,
            preferencias.Where(p => p.ClienteId == c.Id).ToList(),
            compras.Where(x => x.ClienteId == c.Id && porId.ContainsKey(x.LivroId))
                   .Select(x => new CompraHistorico(porId[x.LivroId], x.DataCriacao))
                   .ToList())).ToList();

        var opcoes = new OpcoesDataset
        {
            Semente = semente,
            Repeticoes = repeticoes,
            ClientesForaDoTreino = ChatbotSeedDados.ClientesDaApresentacao.ToHashSet()
        };

        var resultado = GeradorDataset.Gerar(catalogo, clientes, vendidos, opcoes);
        var segredo = _config["Dataset:Segredo"] ?? "segredo-de-desenvolvimento";
        return await DatasetExportador.ExportarAsync(resultado, clientes, pasta, opcoes, segredo, DateTime.UtcNow, ct);
    }
}
