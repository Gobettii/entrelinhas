using Microsoft.EntityFrameworkCore;
using Entrelinhas.Api.Data;
using Entrelinhas.Api.DTOs;
using Entrelinhas.Api.Exceptions;
using Entrelinhas.Api.Models;

namespace Entrelinhas.Api.Services;

public interface INotificacaoService
{
    Task<List<NotificacaoResponseDto>> ConsultarAsync(int clienteId);
    Task<NotificacaoResponseDto> MarcarComoLidaAsync(int id);
}

// RN0046: notificações do cliente (geradas, por exemplo, na autorização da troca)
public class NotificacaoService : INotificacaoService
{
    private readonly ApplicationDbContext _context;

    public NotificacaoService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<NotificacaoResponseDto>> ConsultarAsync(int clienteId)
    {
        var notificacoes = await _context.Notificacoes
            .Where(n => n.ClienteId == clienteId)
            .OrderByDescending(n => n.DataCriacao)
            .ToListAsync();
        return notificacoes.Select(ParaDto).ToList();
    }

    public async Task<NotificacaoResponseDto> MarcarComoLidaAsync(int id)
    {
        var notificacao = await _context.Notificacoes.FindAsync(id)
            ?? throw new ValidacaoException("Notificação não encontrada.");
        _context.UsuarioResponsavel = $"Cliente {notificacao.ClienteId}"; // RNF0012

        notificacao.Lida = true;
        await _context.SaveChangesAsync();
        return ParaDto(notificacao);
    }

    private static NotificacaoResponseDto ParaDto(Notificacao n) => new()
    {
        Id = n.Id,
        ClienteId = n.ClienteId,
        Mensagem = n.Mensagem,
        Lida = n.Lida,
        DataCriacao = n.DataCriacao
    };
}
