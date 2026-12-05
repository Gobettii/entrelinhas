using Entrelinhas.Api.Data;
using Entrelinhas.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Entrelinhas.Api.Services.Chatbot;

public sealed record ContagemLimpeza(int MensagensChat, int FeedbacksResposta, int PreferenciasConversa);

// --limpar-chat-apresentacao (só Development): deixa S001 e S002 sem conversa para a apresentação.
// Apaga SÓ, desses dois clientes: FeedbacksResposta, MensagensChat e PreferenciasCliente com Origem = Conversa.
// Nunca toca em outros clientes, nas preferências de Perfil, em pedidos, livros ou versões do modelo.
public class LimpezaApresentacao
{
    private readonly ApplicationDbContext _db;

    public LimpezaApresentacao(ApplicationDbContext db) => _db = db;

    public async Task<ContagemLimpeza> ContarAsync(CancellationToken ct = default)
    {
        var ids = await IdsDaApresentacaoAsync(ct);
        return new ContagemLimpeza(
            await _db.MensagensChat.CountAsync(m => ids.Contains(m.ClienteId), ct),
            await _db.FeedbacksResposta.CountAsync(f => ids.Contains(f.MensagemChat!.ClienteId), ct),
            await _db.PreferenciasCliente.CountAsync(p => ids.Contains(p.ClienteId) && p.Origem == OrigemPreferencia.Conversa, ct));
    }

    public async Task<ContagemLimpeza> LimparAsync(CancellationToken ct = default)
    {
        var ids = await IdsDaApresentacaoAsync(ct);

        // Transação explícita no PostgreSQL (o provedor em memória dos testes não tem transações)
        await using var transacao = _db.Database.IsRelational() ? await _db.Database.BeginTransactionAsync(ct) : null;

        var feedbacks = await _db.FeedbacksResposta.Where(f => ids.Contains(f.MensagemChat!.ClienteId)).ToListAsync(ct);
        var mensagens = await _db.MensagensChat.Where(m => ids.Contains(m.ClienteId)).ToListAsync(ct);
        var preferencias = await _db.PreferenciasCliente
            .Where(p => ids.Contains(p.ClienteId) && p.Origem == OrigemPreferencia.Conversa)
            .ToListAsync(ct);

        _db.UsuarioResponsavel = "Limpeza apresentação"; // RNF0012
        _db.FeedbacksResposta.RemoveRange(feedbacks);
        _db.MensagensChat.RemoveRange(mensagens);
        _db.PreferenciasCliente.RemoveRange(preferencias);
        await _db.SaveChangesAsync(ct);

        if (transacao is not null) await transacao.CommitAsync(ct);
        return new ContagemLimpeza(mensagens.Count, feedbacks.Count, preferencias.Count);
    }

    private async Task<List<int>> IdsDaApresentacaoAsync(CancellationToken ct)
    {
        var codigos = ChatbotSeedDados.ClientesDaApresentacao.ToList();
        return await _db.Clientes.AsNoTracking().Where(c => codigos.Contains(c.Codigo)).Select(c => c.Id).ToListAsync(ct);
    }
}
