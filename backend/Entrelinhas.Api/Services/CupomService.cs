using Microsoft.EntityFrameworkCore;
using Entrelinhas.Api.Data;
using Entrelinhas.Api.DTOs;
using Entrelinhas.Api.Exceptions;
using Entrelinhas.Api.Models;

namespace Entrelinhas.Api.Services;

public interface ICupomService
{
    Task<CupomResponseDto> CriarAsync(CupomCreateDto dto);
    Task<List<CupomResponseDto>> ConsultarDisponiveisAsync(int? clienteId);
}

// A geração de cupons de troca está fora do escopo: este serviço apenas
// permite carregar cupons previamente na base para a demonstração.
public class CupomService : ICupomService
{
    private readonly ApplicationDbContext _context;

    public CupomService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<CupomResponseDto> CriarAsync(CupomCreateDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Codigo))
            throw new ValidacaoException("O código do cupom é obrigatório.");
        if (dto.Valor <= 0)
            throw new ValidacaoException("O valor do cupom deve ser maior que zero.");
        if (!Enum.TryParse<TipoCupom>(dto.Tipo, true, out var tipo))
            throw new ValidacaoException("Tipo de cupom inválido (Troca ou Promocional).");

        var codigo = dto.Codigo.Trim().ToUpper();
        if (await _context.Cupons.AnyAsync(c => c.Codigo == codigo))
            throw new ValidacaoException("Já existe um cupom com este código.");

        var cupom = new Cupom
        {
            Codigo = codigo,
            Tipo = tipo,
            Valor = dto.Valor,
            ClienteId = dto.ClienteId,
            Utilizado = false
        };

        _context.Cupons.Add(cupom);
        await _context.SaveChangesAsync();
        return ParaDto(cupom);
    }

    public async Task<List<CupomResponseDto>> ConsultarDisponiveisAsync(int? clienteId)
    {
        var query = _context.Cupons.Where(c => !c.Utilizado);
        if (clienteId != null)
        {
            query = query.Where(c => c.ClienteId == null || c.ClienteId == clienteId);
        }
        var cupons = await query.OrderBy(c => c.Codigo).ToListAsync();
        return cupons.Select(ParaDto).ToList();
    }

    public static CupomResponseDto ParaDto(Cupom c) => new()
    {
        Id = c.Id,
        Codigo = c.Codigo,
        Tipo = c.Tipo.ToString(),
        Valor = c.Valor,
        ClienteId = c.ClienteId,
        Utilizado = c.Utilizado
    };
}