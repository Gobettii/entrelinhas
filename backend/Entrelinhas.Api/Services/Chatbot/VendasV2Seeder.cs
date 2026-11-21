using Entrelinhas.Api.Data;
using Entrelinhas.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Entrelinhas.Api.Services.Chatbot;

public sealed record SeedVendasV2Resultado(int Pedidos, int Clientes);

// Dados de TESTE do Passo 10: "novas vendas entrando na nova versão". Para S003 a S009 (nunca S001, S002;
// S010 continua sem compras, o caso de cliente novo), 1 ou 2 compras novas, pedido ENTREGUE com data "agora",
// de livros ativos, com estoque e que o cliente ainda não comprou. Escolha determinística, preferências primeiro.
// Sem baixa de estoque (como o ChatbotSeeder): a disponibilidade do catálogo não muda entre as versões.
// Idempotente: pula o cliente que já tem um pedido marcado com a observação deste seed.
public class VendasV2Seeder
{
    public const string Observacao = "Dados de desenvolvimento (seed de vendas v2 do chatbot)";
    public static readonly IReadOnlyList<string> Clientes = new[] { "S003", "S004", "S005", "S006", "S007", "S008", "S009" };

    private readonly ApplicationDbContext _db;

    public VendasV2Seeder(ApplicationDbContext db) => _db = db;

    public async Task<SeedVendasV2Resultado> ExecutarAsync(DateTime agoraUtc, CancellationToken ct = default)
    {
        _db.UsuarioResponsavel = "Seed vendas v2"; // RNF0012

        var livros = await _db.Livros.AsNoTracking()
            .Where(l => l.Ativo && l.QuantidadeEstoque > 0)
            .Select(l => new { l.Id, l.Categoria, l.Autor, l.PrecoVenda })
            .ToListAsync(ct);

        var pedidos = 0;
        var clientes = 0;
        foreach (var codigo in Clientes)
        {
            if (ChatbotSeedDados.ClientesDaApresentacao.Contains(codigo)) continue; // defesa extra

            var cliente = await _db.Clientes.AsNoTracking()
                .Where(c => c.Codigo == codigo && c.Ativo)
                .Select(c => new { c.Id })
                .FirstOrDefaultAsync(ct);
            if (cliente is null) continue;

            var jaSemeado = await _db.Pedidos.AnyAsync(
                p => p.ClienteId == cliente.Id && p.Historico.Any(h => h.Observacao == Observacao), ct);
            if (jaSemeado) continue;

            var comprados = await _db.Pedidos.AsNoTracking()
                .Where(p => p.ClienteId == cliente.Id)
                .SelectMany(p => p.Itens.Select(i => i.LivroId))
                .ToListAsync(ct);
            var preferencias = await _db.PreferenciasCliente.AsNoTracking()
                .Where(p => p.ClienteId == cliente.Id)
                .ToListAsync(ct);

            var quantidade = 1 + GeradorDataset.SementeEstavel($"vendas-v2|{codigo}") % 2; // 1 ou 2
            var escolhidos = livros
                .Where(l => !comprados.Contains(l.Id))
                .OrderByDescending(l => preferencias.Any(p =>
                    (p.Tipo == TipoPreferencia.Categoria && PreferenciaService.Mesmo(p.Valor, l.Categoria)) ||
                    (p.Tipo == TipoPreferencia.Autor && PreferenciaService.Mesmo(p.Valor, l.Autor))))
                .ThenBy(l => GeradorDataset.SementeEstavel($"vendas-v2|{codigo}|{l.Id}"))
                .Take(quantidade)
                .ToList();
            if (escolhidos.Count == 0) continue;

            for (var i = 0; i < escolhidos.Count; i++)
            {
                var livro = escolhidos[i];
                var data = agoraUtc.AddMinutes(i); // ordem estável na linha do tempo
                var pedido = new Pedido
                {
                    ClienteId = cliente.Id,
                    DataCriacao = data,
                    Status = StatusPedido.Entregue,
                    Subtotal = livro.PrecoVenda,
                    Frete = 0m,
                    Total = livro.PrecoVenda
                };
                pedido.Itens.Add(new ItemPedido { LivroId = livro.Id, Quantidade = 1, PrecoUnitario = livro.PrecoVenda });
                pedido.Historico.Add(new HistoricoStatusPedido { Status = StatusPedido.Entregue, DataHora = data, Observacao = Observacao });
                _db.Pedidos.Add(pedido);
                pedidos++;
            }
            clientes++;
            await _db.SaveChangesAsync(ct);
        }

        return new SeedVendasV2Resultado(pedidos, clientes);
    }
}
