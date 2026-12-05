using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace Entrelinhas.Api.Services.Chatbot;

public sealed class OllamaOptions
{
    public string BaseUrl { get; set; } = "http://localhost:11434";
    // Usado só quando não há versão ativa em VersoesModelo
    public string Modelo { get; set; } = "entrelinhas-rec-v0";
    public int TimeoutSegundos { get; set; } = 120;
}

// Falha de comunicação com o Ollama (fora do ar, tempo esgotado, resposta inesperada)
public sealed class OllamaIndisponivelException : Exception
{
    public OllamaIndisponivelException(string mensagem, Exception? inner = null) : base(mensagem, inner) { }
}

// Interface para os testes poderem trocar o Ollama por um falso
public interface IOllamaClient
{
    Task<string> ConversarAsync(string modelo, IReadOnlyList<MensagemPrompt> mensagens, double temperatura, CancellationToken ct = default);
}

public sealed class OllamaClient : IOllamaClient
{
    private readonly HttpClient _http;

    public OllamaClient(HttpClient http) => _http = http;

    public async Task<string> ConversarAsync(string modelo, IReadOnlyList<MensagemPrompt> mensagens, double temperatura, CancellationToken ct = default)
    {
        var corpo = new
        {
            model = modelo,
            messages = mensagens.Select(m => new { role = m.Role, content = m.Content }),
            stream = false,
            format = "json", // o Ollama só devolve JSON válido (primeira camada de proteção)
            options = new { temperature = temperatura, num_ctx = 4096 }
        };

        try
        {
            using var resposta = await _http.PostAsJsonAsync("/api/chat", corpo, ct);
            if (!resposta.IsSuccessStatusCode)
                throw new OllamaIndisponivelException($"o Ollama respondeu {(int)resposta.StatusCode}");

            await using var fluxo = await resposta.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(fluxo, cancellationToken: ct);
            return doc.RootElement.GetProperty("message").GetProperty("content").GetString() ?? string.Empty;
        }
        catch (HttpRequestException ex)
        {
            throw new OllamaIndisponivelException("não foi possível falar com o Ollama", ex);
        }
        catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
        {
            throw new OllamaIndisponivelException("tempo esgotado", ex);
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw new OllamaIndisponivelException("resposta inesperada do Ollama", ex);
        }
    }
}
