using Microsoft.EntityFrameworkCore;
using Entrelinhas.Api.Data;
using Entrelinhas.Api.DTOs;
using Entrelinhas.Api.Exceptions;
using Entrelinhas.Api.Models;

namespace Entrelinhas.Api.Services;

public interface ITrocaService
{
    Task<TrocaResponseDto> SolicitarAsync(TrocaCreateDto dto);
    Task<List<TrocaResponseDto>> ConsultarAsync(string? status, int? clienteId, int? pedidoId);
    Task<TrocaResponseDto> AutorizarAsync(int id);
    Task<TrocaResponseDto> ConfirmarRecebimentoAsync(int id, ConfirmarRecebimentoDto dto);
}

// Troca de itens ou da compra inteira: EM TROCA -> TROCA AUTORIZADA -> TROCADO
public class TrocaService : ITrocaService
{
    private readonly ApplicationDbContext _context;

    public TrocaService(ApplicationDbContext context)
    {
        _context = context;
    }

    // RF0041 / RN0041 / RN0043
    public async Task<TrocaResponseDto> SolicitarAsync(TrocaCreateDto dto)
    {
        _context.UsuarioResponsavel = $"Cliente {dto.ClienteId}"; // RNF0012

        var pedido = await _context.Pedidos
            .Include(p => p.Cliente)
            .Include(p => p.Itens).ThenInclude(i => i.Livro)
            .Include(p => p.Historico)
            .FirstOrDefaultAsync(p => p.Id == dto.PedidoId)
            ?? throw new ValidacaoException("Pedido não encontrado.");
        if (pedido.ClienteId != dto.ClienteId)
            throw new ValidacaoException("O pedido não pertence a este cliente.");

        // RN0043: somente pedidos ENTREGUE podem receber solicitação de troca
        if (pedido.Status != StatusPedido.Entregue)
            throw new ValidacaoException(
                $"Somente pedidos ENTREGUE podem ser trocados. O pedido #{pedido.Id} está " +
                $"{PedidoService.StatusParaTexto(pedido.Status)}.");

        if (!Enum.TryParse<TipoTroca>(dto.Tipo, true, out var tipo))
            throw new ValidacaoException("Tipo de troca inválido (Item ou Compra).");

        // Quantidades de cada livro já incluídas em trocas anteriores deste pedido
        var jaSolicitado = await _context.ItensTroca
            .Where(i => _context.PedidosTroca.Any(t => t.Id == i.PedidoTrocaId && t.PedidoId == pedido.Id))
            .GroupBy(i => i.LivroId)
            .Select(g => new { LivroId = g.Key, Quantidade = g.Sum(i => i.Quantidade) })
            .ToDictionaryAsync(g => g.LivroId, g => g.Quantidade);

        var itens = new List<ItemTroca>();
        if (tipo == TipoTroca.Compra)
        {
            if (jaSolicitado.Count > 0)
                throw new ValidacaoException(
                    "Já existem itens deste pedido em troca. Solicite a troca dos itens restantes individualmente.");

            itens = pedido.Itens.Select(i => new ItemTroca
            {
                LivroId = i.LivroId,
                Livro = i.Livro,
                Quantidade = i.Quantidade,
                PrecoUnitario = i.PrecoUnitario
            }).ToList();
        }
        else
        {
            var selecionados = dto.Itens
                .GroupBy(i => i.LivroId)
                .Select(g => new { LivroId = g.Key, Quantidade = g.Sum(i => i.Quantidade) })
                .ToList();
            if (selecionados.Count == 0)
                throw new ValidacaoException("Selecione ao menos um item para troca.");

            foreach (var selecionado in selecionados)
            {
                var item = pedido.Itens.FirstOrDefault(i => i.LivroId == selecionado.LivroId)
                    ?? throw new ValidacaoException($"O livro {selecionado.LivroId} não faz parte do pedido #{pedido.Id}.");
                if (selecionado.Quantidade <= 0)
                    throw new ValidacaoException($"A quantidade a trocar de \"{item.Livro!.Titulo}\" deve ser maior que zero.");

                var disponivel = item.Quantidade - jaSolicitado.GetValueOrDefault(item.LivroId);
                if (selecionado.Quantidade > disponivel)
                    throw new ValidacaoException(
                        $"A quantidade a trocar de \"{item.Livro!.Titulo}\" é superior à disponível para troca ({disponivel}).");

                itens.Add(new ItemTroca
                {
                    LivroId = item.LivroId,
                    Livro = item.Livro,
                    Quantidade = selecionado.Quantidade,
                    PrecoUnitario = item.PrecoUnitario
                });
            }
        }

        var agora = DateTime.UtcNow;
        var troca = new PedidoTroca
        {
            PedidoId = pedido.Id,
            Pedido = pedido,
            ClienteId = pedido.ClienteId,
            Tipo = tipo,
            Status = StatusTroca.EmTroca,
            Motivo = dto.Motivo.Trim(),
            DataSolicitacao = agora,
            Itens = itens
        };
        _context.PedidosTroca.Add(troca);

        // RN0041: troca de toda a compra coloca o pedido EM TROCA
        if (tipo == TipoTroca.Compra)
            MudarStatusPedido(pedido, StatusPedido.EmTroca, agora, "Troca da compra solicitada pelo cliente.");

        await _context.SaveChangesAsync();
        return ParaResponse(troca);
    }

    // RF0043: visualização das trocas, com filtro por status
    public async Task<List<TrocaResponseDto>> ConsultarAsync(string? status, int? clienteId, int? pedidoId)
    {
        var query = ConsultaCompleta();
        if (!string.IsNullOrWhiteSpace(status))
        {
            var filtro = Enum.GetValues<StatusTroca>()
                .Where(s => StatusParaTexto(s) == status.Trim().ToUpper())
                .ToList();
            if (filtro.Count == 0)
                throw new ValidacaoException($"Status de troca inválido: {status}.");
            query = query.Where(t => t.Status == filtro[0]);
        }
        if (clienteId != null)
            query = query.Where(t => t.ClienteId == clienteId);
        if (pedidoId != null)
            query = query.Where(t => t.PedidoId == pedidoId);

        var trocas = await query.OrderByDescending(t => t.DataSolicitacao).ToListAsync();
        return trocas.Select(ParaResponse).ToList();
    }

    // RF0042: EM TROCA -> TROCA AUTORIZADA, com notificação ao cliente (RN0046)
    public async Task<TrocaResponseDto> AutorizarAsync(int id)
    {
        _context.UsuarioResponsavel = "Administrador"; // RNF0012

        var troca = await ObterParaAlterarAsync(id, StatusTroca.EmTroca, StatusTroca.TrocaAutorizada);
        var agora = DateTime.UtcNow;
        troca.Status = StatusTroca.TrocaAutorizada;

        if (troca.Tipo == TipoTroca.Compra)
            MudarStatusPedido(troca.Pedido!, StatusPedido.TrocaAutorizada, agora, $"Troca da compra autorizada (troca #{troca.Id}).");

        _context.Notificacoes.Add(new Notificacao
        {
            ClienteId = troca.ClienteId,
            Mensagem = $"Sua troca #{troca.Id} do pedido #{troca.PedidoId} foi autorizada. " +
                       "Envie os itens para que possamos confirmar o recebimento e gerar o seu cupom de troca.",
            Lida = false,
            DataCriacao = agora
        });

        await _context.SaveChangesAsync();
        return ParaResponse(troca);
    }

    // RF0044 / RN0042 / RF0045 / RF0054: TROCA AUTORIZADA -> TROCADO, cupom de troca e reentrada no estoque
    public async Task<TrocaResponseDto> ConfirmarRecebimentoAsync(int id, ConfirmarRecebimentoDto dto)
    {
        _context.UsuarioResponsavel = "Administrador"; // RNF0012

        var troca = await ObterParaAlterarAsync(id, StatusTroca.TrocaAutorizada, StatusTroca.Trocado);
        var agora = DateTime.UtcNow;
        troca.Status = StatusTroca.Trocado;
        troca.RetornaEstoque = dto.RetornaEstoque;

        // RF0045: cupom de troca com o valor pago nos itens trocados (sem frete)
        troca.CupomGerado = new Cupom
        {
            Codigo = "TROCA-" + Guid.NewGuid().ToString("N")[..8].ToUpper(),
            Tipo = TipoCupom.Troca,
            Valor = ValorDosItens(troca),
            ClienteId = troca.ClienteId,
            Utilizado = false
        };

        // RF0044 / RF0054: reentrada no estoque somente se o administrador indicar
        if (dto.RetornaEstoque)
        {
            foreach (var item in troca.Itens)
            {
                item.Livro!.QuantidadeEstoque += item.Quantidade;
                _context.EntradasEstoque.Add(new EntradaEstoque
                {
                    LivroId = item.LivroId,
                    Quantidade = item.Quantidade,
                    ValorCusto = item.Livro.ValorCustoMaximo, // mantém o preço de venda
                    Fornecedor = $"Reentrada da troca #{troca.Id}",
                    DataEntrada = DateOnly.FromDateTime(agora)
                });
            }
        }

        if (troca.Tipo == TipoTroca.Compra)
            MudarStatusPedido(troca.Pedido!, StatusPedido.Trocado, agora, $"Itens da troca #{troca.Id} recebidos.");

        await _context.SaveChangesAsync();
        return ParaResponse(troca);
    }

    // ---------- auxiliares ----------

    private IQueryable<PedidoTroca> ConsultaCompleta() => _context.PedidosTroca
        .Include(t => t.Pedido).ThenInclude(p => p!.Cliente)
        .Include(t => t.Pedido).ThenInclude(p => p!.Historico)
        .Include(t => t.Itens).ThenInclude(i => i.Livro)
        .Include(t => t.CupomGerado)
        .AsSplitQuery();

    private async Task<PedidoTroca> ObterParaAlterarAsync(int id, StatusTroca esperado, StatusTroca novo)
    {
        var troca = await ConsultaCompleta().FirstOrDefaultAsync(t => t.Id == id)
            ?? throw new ValidacaoException("Pedido de troca não encontrado.");
        if (troca.Status != esperado)
            throw new ValidacaoException(
                $"Só é possível mudar para {StatusParaTexto(novo)} uma troca {StatusParaTexto(esperado)}. " +
                $"A troca #{troca.Id} está {StatusParaTexto(troca.Status)}.");
        return troca;
    }

    private static void MudarStatusPedido(Pedido pedido, StatusPedido status, DateTime dataHora, string observacao)
    {
        pedido.Status = status;
        pedido.Historico.Add(new HistoricoStatusPedido
        {
            Status = status,
            DataHora = dataHora,
            Observacao = observacao
        });
    }

    private static decimal ValorDosItens(PedidoTroca t) => t.Itens.Sum(i => i.PrecoUnitario * i.Quantidade);

    internal static string StatusParaTexto(StatusTroca status) => status switch
    {
        StatusTroca.EmTroca => "EM TROCA",
        StatusTroca.TrocaAutorizada => "TROCA AUTORIZADA",
        StatusTroca.Trocado => "TROCADO",
        _ => status.ToString()
    };

    private static TrocaResponseDto ParaResponse(PedidoTroca t) => new()
    {
        Id = t.Id,
        PedidoId = t.PedidoId,
        ClienteId = t.ClienteId,
        ClienteNome = t.Pedido?.Cliente?.Nome ?? string.Empty,
        Tipo = t.Tipo.ToString(),
        Status = StatusParaTexto(t.Status),
        Motivo = t.Motivo,
        DataSolicitacao = t.DataSolicitacao,
        RetornaEstoque = t.RetornaEstoque,
        Valor = ValorDosItens(t),
        Itens = t.Itens.Select(i => new ItemTrocaResponseDto
        {
            LivroId = i.LivroId,
            Titulo = i.Livro?.Titulo ?? string.Empty,
            Quantidade = i.Quantidade,
            PrecoUnitario = i.PrecoUnitario
        }).ToList(),
        CupomGerado = t.CupomGerado == null ? null : CupomService.ParaDto(t.CupomGerado)
    };
}
