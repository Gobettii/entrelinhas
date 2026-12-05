using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Entrelinhas.Api.Data;
using Entrelinhas.Api.DTOs;
using Entrelinhas.Api.Exceptions;
using Entrelinhas.Api.Models;

namespace Entrelinhas.Api.Services;

public interface IAnaliseService
{
    Task<AnaliseVendasResponseDto> VendasPorCategoriaAsync(string? inicio, string? fim, IEnumerable<string>? categorias);
    Task<List<string>> CategoriasAsync();
}

// RF0055 / RF0056 / RF0057 / RN0071 / RN0072 / RN0073: histórico de vendas por categoria e mês
// Período com dia (decisão declarada): início e fim em yyyy-MM-dd, o agrupamento continua por mês.
// Também aceita yyyy-MM (mês inteiro: início no dia 1, fim no último dia do mês).
public class AnaliseService : IAnaliseService
{
    // O mês de uma compra é o do horário de Brasília (decisão declarada)
    public const string FusoHorario = "America/Sao_Paulo";
    private const int MaximoMeses = 24; // RN0072

    private readonly ApplicationDbContext _context;

    public AnaliseService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<AnaliseVendasResponseDto> VendasPorCategoriaAsync(string? inicio, string? fim, IEnumerable<string>? categorias)
    {
        // ---------- Validações (RF0056, RN0072, RF0057) ----------
        var dataInicio = LerData(inicio, "início", fimDoPeriodo: false);
        var dataFim = LerData(fim, "fim", fimDoPeriodo: true);
        if (dataFim < dataInicio)
            throw new ValidacaoException("A data de fim não pode ser anterior à data de início.");

        // RN0072: meses do calendário que o período toca (o 1º e o último podem ser parciais)
        var mesInicio = new DateOnly(dataInicio.Year, dataInicio.Month, 1);
        var mesFim = new DateOnly(dataFim.Year, dataFim.Month, 1);
        var quantidadeMeses = (mesFim.Year * 12 + mesFim.Month) - (mesInicio.Year * 12 + mesInicio.Month) + 1;
        if (quantidadeMeses > MaximoMeses)
            throw new ValidacaoException($"O período deve ter de 1 a {MaximoMeses} meses. O período informado tem {quantidadeMeses} meses.");

        var selecionadas = (categorias ?? [])
            .Select(c => c?.Trim() ?? "") // "categorias=" vazio chega como null
            .Where(c => c != "")
            .Distinct()
            .ToList();
        if (selecionadas.Count == 0)
            throw new ValidacaoException("Selecione ao menos uma categoria.");

        // ---------- Período em UTC: de 00:00 do início até 00:00 do dia seguinte ao fim, no horário de Brasília ----------
        var fuso = TimeZoneInfo.FindSystemTimeZoneById(FusoHorario);
        var inicioUtc = TimeZoneInfo.ConvertTimeToUtc(dataInicio.ToDateTime(TimeOnly.MinValue), fuso);
        var fimUtc = TimeZoneInfo.ConvertTimeToUtc(dataFim.AddDays(1).ToDateTime(TimeOnly.MinValue), fuso);

        // ---------- RNF0011: uma única consulta agrupada no banco (categoria, mês) ----------
        // Só compras ENTREGUE (critério do professor); valor = preço unitário x quantidade, sem frete e sem cupom
        var totais = await (
                from item in _context.ItensPedido
                join pedido in _context.Pedidos on item.PedidoId equals pedido.Id
                join livro in _context.Livros on item.LivroId equals livro.Id
                where pedido.Status == StatusPedido.Entregue
                      && pedido.DataCriacao >= inicioUtc && pedido.DataCriacao < fimUtc
                      && selecionadas.Contains(livro.Categoria)
                group item by new
                {
                    livro.Categoria,
                    // traduzido pelo Npgsql para "DataCriacao AT TIME ZONE 'America/Sao_Paulo'"
                    Ano = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(pedido.DataCriacao, FusoHorario).Year,
                    Mes = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(pedido.DataCriacao, FusoHorario).Month
                }
                into g
                select new { g.Key.Categoria, g.Key.Ano, g.Key.Mes, Valor = g.Sum(i => i.PrecoUnitario * i.Quantidade) })
            .ToListAsync();

        // ---------- RN0073: meses sem venda valem R$ 0,00 ----------
        var meses = Enumerable.Range(0, quantidadeMeses).Select(i => mesInicio.AddMonths(i)).ToList();
        var series = selecionadas.Select(categoria => new SerieCategoriaDto
        {
            Categoria = categoria,
            Valores = meses
                .Select(m => totais
                    .Where(t => t.Categoria == categoria && t.Ano == m.Year && t.Mes == m.Month)
                    .Sum(t => t.Valor))
                .ToList()
        }).ToList();

        return new AnaliseVendasResponseDto
        {
            Inicio = FormatarData(dataInicio),
            Fim = FormatarData(dataFim),
            Meses = meses.Select(FormatarMes).ToList(),
            Series = series
        };
    }

    public Task<List<string>> CategoriasAsync() => _context.Livros
        .Select(l => l.Categoria)
        .Where(c => c != "")
        .Distinct()
        .OrderBy(c => c)
        .ToListAsync();

    // ---------- auxiliares ----------

    // yyyy-MM-dd; yyyy-MM vale como o mês inteiro (dia 1 no início, último dia no fim)
    private static DateOnly LerData(string? valor, string campo, bool fimDoPeriodo)
    {
        if (string.IsNullOrWhiteSpace(valor))
            throw new ValidacaoException($"Informe a data de {campo}.");
        var texto = valor.Trim();
        if (DateOnly.TryParseExact(texto, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var data))
            return data;
        if (DateOnly.TryParseExact(texto + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var mes))
            return fimDoPeriodo ? mes.AddMonths(1).AddDays(-1) : mes;
        throw new ValidacaoException($"A data de {campo} deve estar no formato dia/mês/ano (yyyy-MM-dd).");
    }

    public static string FormatarMes(DateOnly mes) => mes.ToString("yyyy-MM", CultureInfo.InvariantCulture);
    public static string FormatarData(DateOnly data) => data.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
