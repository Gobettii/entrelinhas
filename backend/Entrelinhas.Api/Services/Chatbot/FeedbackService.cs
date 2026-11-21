using Entrelinhas.Api.Data;
using Entrelinhas.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Entrelinhas.Api.Services.Chatbot;

// Lê do banco as respostas avaliadas (com a pergunta que as originou) e chama o FeedbackExportador.
public class FeedbackService
{
    private readonly ApplicationDbContext _db;
    private readonly IConfiguration _config;

    public FeedbackService(ApplicationDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    public async Task<IReadOnlyList<RegistroFeedback>> CarregarAsync(CancellationToken ct = default)
    {
        var feedbacks = await _db.FeedbacksResposta.AsNoTracking()
            .Select(f => new { f.Id, f.MensagemChatId, f.Util })
            .ToListAsync(ct);
        var idsMensagens = feedbacks.Select(f => f.MensagemChatId).ToList();

        var respostas = await _db.MensagensChat.AsNoTracking()
            .Where(m => idsMensagens.Contains(m.Id) && m.Papel == PapelMensagem.Assistente)
            .ToDictionaryAsync(m => m.Id, ct);
        var idsClientes = respostas.Values.Select(m => m.ClienteId).Distinct().ToList();

        // A pergunta é a mensagem do cliente imediatamente anterior à resposta (mesmo cliente)
        var perguntas = await _db.MensagensChat.AsNoTracking()
            .Where(m => idsClientes.Contains(m.ClienteId) && m.Papel == PapelMensagem.Cliente)
            .Select(m => new { m.Id, m.ClienteId, m.Texto })
            .ToListAsync(ct);
        var codigos = await _db.Clientes.AsNoTracking()
            .Where(c => idsClientes.Contains(c.Id))
            .ToDictionaryAsync(c => c.Id, c => c.Codigo, ct);
        var versoes = await _db.VersoesModelo.AsNoTracking().ToDictionaryAsync(v => v.Id, v => v.Nome, ct);

        return feedbacks
            .Where(f => respostas.ContainsKey(f.MensagemChatId))
            .Select(f =>
            {
                var m = respostas[f.MensagemChatId];
                var pergunta = perguntas
                    .Where(p => p.ClienteId == m.ClienteId && p.Id < m.Id)
                    .MaxBy(p => p.Id)?.Texto;
                return new RegistroFeedback(
                    f.Id, m.Id, codigos.GetValueOrDefault(m.ClienteId, string.Empty),
                    m.VersaoModeloId is int v ? versoes.GetValueOrDefault(v) : null,
                    f.Util, m.TipoResposta, pergunta, m.Texto, m.ContextoJson, m.SaidaBruta, m.ResultadoValidacao);
            })
            .ToList();
    }

    public async Task<ResumoFeedback> ExportarAsync(string pasta, CancellationToken ct = default)
    {
        var registros = await CarregarAsync(ct);
        var segredo = _config["Dataset:Segredo"] ?? "segredo-de-desenvolvimento"; // o mesmo do DatasetService
        return await FeedbackExportador.ExportarAsync(
            registros, pasta, ChatbotSeedDados.ClientesDaApresentacao.ToHashSet(), segredo, DateTime.UtcNow, ct);
    }
}
