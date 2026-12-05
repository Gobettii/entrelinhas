using System.Text.Encodings.Web;
using System.Text.Json;
using Entrelinhas.Api.Data;
using Entrelinhas.Api.Exceptions;
using Entrelinhas.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Entrelinhas.Api.Services.Chatbot;

public sealed record LivroChatDto(int Id, string Titulo, string Autor, string Categoria, int NumeroPaginas, decimal PrecoVenda);

// Tipo: "Categoria" ou "Autor"; Valor canônico do catálogo. Só sugere: quem grava é o POST de preferências.
public sealed record SugestaoPreferenciaDto(string Tipo, string Valor);

public sealed record RespostaChatDto(
    int MensagemId, string Texto, string? Tipo, IReadOnlyList<LivroChatDto> Livros,
    IReadOnlyList<SugestaoPreferenciaDto> SugestoesPreferencia);

// Uma chamada ao modelo: a saída bruta e a validação dela (ou o erro de comunicação com o Ollama)
public sealed record TentativaModelo(double Temperatura, string? Saida, ResultadoValidacao? Validacao, string? ErroOllama);

// Resultado do pipeline do chat, antes de qualquer gravação
public sealed record ExecucaoChat(
    string PerguntaProtegida,
    ResultadoSelecao Selecao,
    ContextoPrompt Contexto,
    IReadOnlyList<MensagemPrompt> Mensagens,
    IReadOnlyList<TentativaModelo> Tentativas,
    ResultadoValidacao? Aprovado,
    bool Indisponivel,
    string Motivo,
    string? SaidaBruta,
    string TextoFinal);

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

    // Formato do ContextoJson gravado: [{"role":"system","content":...},{"role":"user","content":...}]
    // (o seed de feedback grava pelo mesmo método)
    public static string SerializarContexto(IReadOnlyList<MensagemPrompt> mensagens) =>
        JsonSerializer.Serialize(mensagens, JsonContexto);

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

        var versao = await _db.VersoesModelo.AsNoTracking().FirstOrDefaultAsync(v => v.Ativa, ct);
        var modelo = versao?.Nome ?? _opcoes.Modelo;

        // Livro da última resposta do assistente a este cliente, se ela indicou exatamente 1 livro
        var ultimosLivros = await _db.MensagensChat.AsNoTracking()
            .Where(m => m.ClienteId == cliente.Id && m.Papel == PapelMensagem.Assistente)
            .OrderByDescending(m => m.Id)
            .Select(m => m.LivroIds)
            .FirstOrDefaultAsync(ct);
        int? livroAnterior = ultimosLivros is { Count: 1 } ? ultimosLivros[0] : null;

        // Livros das 2 últimas respostas do assistente a este cliente (para um pedido de variação)
        var livrosRecentes = (await _db.MensagensChat.AsNoTracking()
                .Where(m => m.ClienteId == cliente.Id && m.Papel == PapelMensagem.Assistente)
                .OrderByDescending(m => m.Id)
                .Take(2)
                .Select(m => m.LivroIds)
                .ToListAsync(ct))
            .SelectMany(ids => ids).Distinct().ToList();

        var execucao = await ExecutarAsync(_candidatos, _ollama, cliente.Id, cliente.Codigo, texto, modelo, ct, livroAnterior, livrosRecentes);
        var perguntaProtegida = execucao.PerguntaProtegida;
        var selecao = execucao.Selecao;
        var mensagens = execucao.Mensagens;
        var aprovado = execucao.Aprovado;
        var textoFinal = execucao.TextoFinal;
        var saidaBruta = execucao.SaidaBruta;
        var motivo = execucao.Motivo;
        var tentativas = execucao.Tentativas.Count;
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
            ContextoJson = SerializarContexto(mensagens),
            SaidaBruta = saidaBruta,
            VersaoModeloId = versao?.Id,
            ResultadoValidacao = motivo,
            Tentativas = tentativas,
            DataCriacao = agora
        };
        _db.MensagensChat.Add(respostaRegistrada);
        await _db.SaveChangesAsync(ct);

        var livros = await CarregarLivrosAsync(livrosIds, ct);
        var sugestoes = await SugerirPreferenciasAsync(aprovado?.Resposta, selecao.Preferencias, ct);
        return new RespostaChatDto(respostaRegistrada.Id, textoFinal, respostaRegistrada.TipoResposta,
            livrosIds.Where(livros.ContainsKey).Select(id => livros[id]).ToList(), sugestoes);
    }

    // O pipeline do chat, SEM gravar nada: máscara -> CandidatosService -> PromptBuilder -> Ollama -> validação,
    // com a 1ª tentativa e uma nova tentativa em temperatura menor (contrato, seção 5). Usado pelo EnviarAsync
    // (que grava o resultado) e pela avaliação manual (que não grava). texto já vem aparado e validado.
    // livroAnteriorId: livro da última resposta (só o chat passa; a avaliação manual não usa histórico).
    public static async Task<ExecucaoChat> ExecutarAsync(
        CandidatosService candidatos, IOllamaClient ollama, int clienteId, string clienteCodigo, string texto, string modelo,
        CancellationToken ct = default, int? livroAnteriorId = null, IReadOnlyCollection<int>? livrosRecentes = null)
    {
        // Proteção de dados (contrato, seção 7): o que vai ao modelo e ao banco já está mascarado
        var perguntaProtegida = MascaradorDados.Mascarar(texto).Texto;

        // livrosRecentes: livros das últimas 2 respostas (só o chat passa; a avaliação manual não usa histórico)
        var selecao = await candidatos.SelecionarAsync(clienteId, perguntaProtegida, ct, livrosRecentes);
        if (livroAnteriorId is int idAnterior)
        {
            var anterior = selecao.Catalogo.FirstOrDefault(l => l.Id == idAnterior);
            var citados = SelecaoLivros.CitadosComLivroAnterior(selecao.Citados, perguntaProtegida, anterior);
            if (!ReferenceEquals(citados, selecao.Citados)) selecao = selecao with { Citados = citados };
        }
        var contexto = ContextoPrompt.De(clienteCodigo, perguntaProtegida, selecao);
        var mensagens = PromptBuilder.Montar(contexto);

        string? saidaBruta = null;
        var motivo = "ok";
        var indisponivel = false;
        ResultadoValidacao? aprovado = null;
        var tentativas = new List<TentativaModelo>();

        foreach (var temperatura in Temperaturas)
        {
            try
            {
                saidaBruta = await ollama.ConversarAsync(modelo, mensagens, temperatura, ct);
            }
            catch (OllamaIndisponivelException ex)
            {
                tentativas.Add(new TentativaModelo(temperatura, null, null, ex.Message));
                motivo = $"ollama: {ex.Message}";
                indisponivel = true;
                break;
            }

            var resultado = RespostaValidator.Validar(saidaBruta, contexto, selecao.Catalogo);
            tentativas.Add(new TentativaModelo(temperatura, saidaBruta, resultado, null));
            motivo = resultado.Motivo;
            if (resultado.Valido)
            {
                aprovado = resultado;
                break;
            }
        }

        var textoFinal = aprovado?.TextoFinal ?? (indisponivel ? MensagemIndisponivel : MensagemPadraoFalha);
        return new ExecucaoChat(perguntaProtegida, selecao, contexto, mensagens, tentativas, aprovado, indisponivel,
            motivo, saidaBruta, textoFinal);
    }

    public const int MaximoSugestoesPreferencia = 2;

    // Critério (e) do enunciado: preferência vinda da conversa. Só para recomendação VALIDADA com
    // criterios.categoria/autor; exclui o que o cliente já salvou e o tipo que já está no limite.
    private async Task<IReadOnlyList<SugestaoPreferenciaDto>> SugerirPreferenciasAsync(
        RespostaModelo? resposta, IReadOnlyList<PreferenciaCliente> salvas, CancellationToken ct)
    {
        if (resposta is null || resposta.Tipo != "recomendacao") return Array.Empty<SugestaoPreferenciaDto>();

        var pedidos = new List<(TipoPreferencia Tipo, string Valor)>();
        if (!string.IsNullOrWhiteSpace(resposta.Criterios.Categoria)) pedidos.Add((TipoPreferencia.Categoria, resposta.Criterios.Categoria));
        if (!string.IsNullOrWhiteSpace(resposta.Criterios.Autor)) pedidos.Add((TipoPreferencia.Autor, resposta.Criterios.Autor));
        if (pedidos.Count == 0) return Array.Empty<SugestaoPreferenciaDto>();

        var sugestoes = new List<SugestaoPreferenciaDto>();
        foreach (var (tipo, valor) in pedidos)
        {
            var doTipo = salvas.Where(p => p.Tipo == tipo).ToList();
            if (doTipo.Count >= PreferenciaService.LimitePorTipo) continue;

            // Mesmo catálogo do POST de preferências: livros ativos
            var catalogo = tipo == TipoPreferencia.Categoria
                ? await _db.Livros.AsNoTracking().Where(l => l.Ativo).Select(l => l.Categoria).Distinct().ToListAsync(ct)
                : await _db.Livros.AsNoTracking().Where(l => l.Ativo).Select(l => l.Autor).Distinct().ToListAsync(ct);

            var canonico = PreferenciaService.Canonico(catalogo, valor);
            if (canonico is null || doTipo.Any(p => PreferenciaService.Mesmo(p.Valor, canonico))) continue;

            sugestoes.Add(new SugestaoPreferenciaDto(tipo.ToString(), canonico));
        }
        return sugestoes.Take(MaximoSugestoesPreferencia).ToList();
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
