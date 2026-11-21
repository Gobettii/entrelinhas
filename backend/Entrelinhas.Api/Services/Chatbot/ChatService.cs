using System.Text.Encodings.Web;
using System.Text.Json;
using Entrelinhas.Api.Data;
using Entrelinhas.Api.Exceptions;
using Entrelinhas.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Entrelinhas.Api.Services.Chatbot;

public sealed record LivroChatDto(int Id, string Titulo, string Autor, string Categoria, int NumeroPaginas, decimal PrecoVenda);

public sealed record RespostaChatDto(int MensagemId, string Texto, string? Tipo, IReadOnlyList<LivroChatDto> Livros);

public sealed record MensagemChatDto(int Id, string Papel, string Texto, DateTime DataCriacao, IReadOnlyList<LivroChatDto> Livros, bool? Util);

// Orquestra o chat: seleção -> PromptBuilder -> Ollama -> validação (com uma nova tentativa) -> registro.
public class ChatService
{
    public const string MensagemPadraoFalha = "Não consegui responder agora, pode reformular?";
    public const string MensagemIndisponivel = "O assistente está indisponível no momento. Tente novamente em instantes.";

    // 1ª tentativa e nova tentativa com temperatura menor (contrato, seção 5)
    private static readonly double[] Temperaturas = { 0.2, 0.0 };

    // Mantém os acentos legíveis no contexto gravado (reaproveitado na geração do dataset)
    private static readonly JsonSerializerOptions JsonContexto = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly ApplicationDbContext _db;
    private readonly CandidatosService _candidatos;
    private readonly IOllamaClient _ollama;
    private readonly OllamaOptions _opcoes;

    public ChatService(ApplicationDbContext db, CandidatosService candidatos, IOllamaClient ollama, IOptions<OllamaOptions> opcoes)
    {
        _db = db;
        _candidatos = candidatos;
        _ollama = ollama;
        _opcoes = opcoes.Value;
    }

    public async Task<RespostaChatDto> EnviarAsync(int clienteId, string? pergunta, CancellationToken ct = default)
    {
        var texto = (pergunta ?? string.Empty).Trim();
        if (texto.Length == 0) throw new ValidacaoException("Escreva uma pergunta.");
        if (texto.Length > PromptBuilder.MaximoPergunta)
            throw new ValidacaoException($"A pergunta pode ter no máximo {PromptBuilder.MaximoPergunta} caracteres.");

        var cliente = await _db.Clientes.AsNoTracking()
            .Where(c => c.Id == clienteId && c.Ativo)
            .Select(c => new { c.Id, c.Codigo })
            .FirstOrDefaultAsync(ct)
            ?? throw new KeyNotFoundException("Cliente não encontrado.");

        // Proteção de dados (contrato, seção 7): o que vai ao modelo e ao banco já está mascarado
        var perguntaProtegida = MascaradorDados.Mascarar(texto).Texto;

        var selecao = await _candidatos.SelecionarAsync(cliente.Id, perguntaProtegida, ct);
        var contexto = ContextoPrompt.De(cliente.Codigo, perguntaProtegida, selecao);
        var mensagens = PromptBuilder.Montar(contexto);

        var versao = await _db.VersoesModelo.AsNoTracking().FirstOrDefaultAsync(v => v.Ativa, ct);
        var modelo = versao?.Nome ?? _opcoes.Modelo;

        string? saidaBruta = null;
        var motivo = "ok";
        var tentativas = 0;
        var indisponivel = false;
        ResultadoValidacao? aprovado = null;

        foreach (var temperatura in Temperaturas)
        {
            tentativas++;
            try
            {
                saidaBruta = await _ollama.ConversarAsync(modelo, mensagens, temperatura, ct);
            }
            catch (OllamaIndisponivelException ex)
            {
                motivo = $"ollama: {ex.Message}";
                indisponivel = true;
                break;
            }

            var resultado = RespostaValidator.Validar(saidaBruta, contexto, selecao.Catalogo);
            motivo = resultado.Motivo;
            if (resultado.Valido)
            {
                aprovado = resultado;
                break;
            }
        }

        var textoFinal = aprovado?.TextoFinal ?? (indisponivel ? MensagemIndisponivel : MensagemPadraoFalha);
        var livrosIds = aprovado?.Resposta?.Livros.ToList() ?? new List<int>();
        var agora = DateTime.UtcNow;

        _db.UsuarioResponsavel = $"Cliente {cliente.Id}"; // RNF0012
        _db.MensagensChat.Add(new MensagemChat
        {
            ClienteId = cliente.Id,
            Papel = PapelMensagem.Cliente,
            Texto = perguntaProtegida,
            DataCriacao = agora
        });
        var respostaRegistrada = new MensagemChat
        {
            ClienteId = cliente.Id,
            Papel = PapelMensagem.Assistente,
            Texto = textoFinal,
            TipoResposta = aprovado?.Resposta?.Tipo,
            LivroIds = livrosIds,
            ContextoJson = JsonSerializer.Serialize(mensagens, JsonContexto),
            SaidaBruta = saidaBruta,
            VersaoModeloId = versao?.Id,
            ResultadoValidacao = motivo,
            Tentativas = tentativas,
            DataCriacao = agora
        };
        _db.MensagensChat.Add(respostaRegistrada);
        await _db.SaveChangesAsync(ct);

        var livros = await CarregarLivrosAsync(livrosIds, ct);
        return new RespostaChatDto(respostaRegistrada.Id, textoFinal, respostaRegistrada.TipoResposta,
            livrosIds.Where(livros.ContainsKey).Select(id => livros[id]).ToList());
    }

    // Critério (d) do enunciado: avaliar cada resposta como útil / não útil. Reavaliar altera a avaliação existente.
    public async Task RegistrarFeedbackAsync(int clienteId, int mensagemId, bool util, CancellationToken ct = default)
    {
        var existe = await _db.MensagensChat.AnyAsync(
            m => m.Id == mensagemId && m.ClienteId == clienteId && m.Papel == PapelMensagem.Assistente, ct);
        if (!existe) throw new KeyNotFoundException("Resposta não encontrada.");

        _db.UsuarioResponsavel = $"Cliente {clienteId}"; // RNF0012
        var feedback = await _db.FeedbacksResposta.FirstOrDefaultAsync(f => f.MensagemChatId == mensagemId, ct);
        if (feedback is null)
        {
            _db.FeedbacksResposta.Add(new FeedbackResposta { MensagemChatId = mensagemId, Util = util, DataCriacao = DateTime.UtcNow });
        }
        else
        {
            feedback.Util = util;
            feedback.DataCriacao = DateTime.UtcNow;
        }
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<MensagemChatDto>> ListarAsync(int clienteId, int limite = 50, CancellationToken ct = default)
    {
        var mensagens = await _db.MensagensChat.AsNoTracking()
            .Where(m => m.ClienteId == clienteId)
            .OrderByDescending(m => m.Id)
            .Take(limite)
            .ToListAsync(ct);
        mensagens.Reverse();

        var ids = mensagens.Select(m => m.Id).ToList();
        var avaliacoes = await _db.FeedbacksResposta.AsNoTracking()
            .Where(f => ids.Contains(f.MensagemChatId))
            .ToDictionaryAsync(f => f.MensagemChatId, f => f.Util, ct);
        var livros = await CarregarLivrosAsync(mensagens.SelectMany(m => m.LivroIds).Distinct().ToList(), ct);

        return mensagens.Select(m => new MensagemChatDto(
            m.Id,
            m.Papel == PapelMensagem.Cliente ? "cliente" : "assistente",
            m.Texto,
            m.DataCriacao,
            m.LivroIds.Where(livros.ContainsKey).Select(id => livros[id]).ToList(),
            avaliacoes.TryGetValue(m.Id, out var util) ? util : null)).ToList();
    }

    // Título, autor, páginas e preço vêm sempre do banco, nunca do texto do modelo
    private async Task<Dictionary<int, LivroChatDto>> CarregarLivrosAsync(List<int> ids, CancellationToken ct)
    {
        if (ids.Count == 0) return new Dictionary<int, LivroChatDto>();
        return await _db.Livros.AsNoTracking()
            .Where(l => ids.Contains(l.Id))
            .Select(l => new LivroChatDto(l.Id, l.Titulo, l.Autor, l.Categoria, l.NumeroPaginas, l.PrecoVenda))
            .ToDictionaryAsync(l => l.Id, ct);
    }
}
