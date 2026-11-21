# Tarefa: Passo 4 do chatbot (RNF0044): endpoint do chat com o Ollama

Continuação dos Passos 1 a 3 (já aplicados). Aplique **só** o que está descrito. Não faça commit. Responda em português (BR).

## O que este passo entrega
Máscara de dados pessoais, cliente HTTP do Ollama, `ChatService` (seleção, prompt, Ollama, validação com uma nova tentativa, registro em `MensagensChat`), feedback útil/não útil e o `ChatController`.

## Regras
- Mesmas pastas e namespaces dos passos anteriores.
- Antes de criar o controller, **leia um controller existente** (por exemplo, o de clientes) e siga a convenção real do projeto para: estilo de rota, tratamento de `ValidacaoException` (400) e de "não encontrado" (404), formato do corpo de erro e o uso de `UsuarioResponsavel`/`X-Perfil`. Se a convenção divergir do que está no arquivo abaixo, ajuste o controller para seguir o projeto, mantendo os mesmos comportamentos (400 para validação, 404 para não encontrado, 204 no feedback) e **me diga o que mudou**.
- `ValidacaoException` já existe no projeto (é usada pelo `AnaliseService`). Use a classe existente: acrescente os `using` necessários em `ChatService.cs`, `ChatController.cs` e `ChatServiceTests.cs`. Não crie outra.
- Confira os tipos reais de `Cliente.Codigo` e `Cliente.Ativo`. Se o `Codigo` não for `string`, ajuste só o necessário no `ChatService` e me avise. Se a criação de `Cliente` nos testes não compilar (propriedades obrigatórias), ajuste **apenas** o seed dos testes.
- Se algo não compilar, corrija só o necessário nos arquivos novos e me diga o que mudou. Se o problema estiver em código existente (além das edições do Passo A), pare e me avise.
- Se algum teste falhar, **não altere a lógica sem me avisar**: mostre o nome do teste, a mensagem e diga se o erro está no teste ou no código.

## Passo A: edição em arquivo existente
Em `Services/Chatbot/CandidatosService.cs`, o resultado da seleção passa a carregar o catálogo (o validador precisa dele). Faça **somente** estas duas mudanças:

1. No record `ResultadoSelecao`, acrescente um parâmetro no fim:
   `IReadOnlyList<PreferenciaCliente> Preferencias);` passa a
   `IReadOnlyList<PreferenciaCliente> Preferencias,` + nova linha `IReadOnlyList<LivroResumo> Catalogo);`
2. No `return new ResultadoSelecao(...)`, acrescente `catalogo` como último argumento (depois de `preferencias`).

## Passo B: arquivos novos na API

### `Services/Chatbot/MascaradorDados.cs`
```csharp
using System.Text.RegularExpressions;

namespace Entrelinhas.Api.Services.Chatbot;

public sealed record TextoMascarado(string Texto, int Ocorrencias);

// Contrato do chatbot, seção 7: o cliente pode escrever dados pessoais na própria pergunta.
// Esta máscara roda ANTES de a pergunta ir para o modelo, para o banco e para o dataset de treino.
// Limitação declarada: nomes próprios e endereços por extenso não são detectados por regras.
public static class MascaradorDados
{
    public const string Marcacao = "[DADO REMOVIDO]";

    // A ordem importa: padrões mais longos e específicos primeiro
    private static readonly Regex[] Padroes =
    {
        new(@"[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}", RegexOptions.Compiled),                              // e-mail
        new(@"(?<!\d)\d(?:[ \-]?\d){12,18}(?!\d)", RegexOptions.Compiled),                                              // cartão (13 a 19 dígitos)
        new(@"(?<!\d)\d{3}\.?\d{3}\.?\d{3}-?\d{2}(?!\d)", RegexOptions.Compiled),                                       // CPF
        new(@"(?<!\d)\d{5}-\d{3}(?!\d)", RegexOptions.Compiled),                                                        // CEP
        new(@"(?<!\d)(?:\+?55\s?)?(?:\(?\d{2}\)?\s?)?9?\d{4}[\-\s]?\d{4}(?!\d)", RegexOptions.Compiled),                // telefone
    };

    public static TextoMascarado Mascarar(string? texto)
    {
        if (string.IsNullOrEmpty(texto)) return new TextoMascarado(string.Empty, 0);

        var ocorrencias = 0;
        var resultado = texto;
        foreach (var padrao in Padroes)
        {
            resultado = padrao.Replace(resultado, _ =>
            {
                ocorrencias++;
                return Marcacao;
            });
        }
        return new TextoMascarado(resultado, ocorrencias);
    }
}
```

### `Services/Chatbot/OllamaClient.cs`
```csharp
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
```

### `Services/Chatbot/ChatService.cs`
```csharp
using System.Text.Encodings.Web;
using System.Text.Json;
using Entrelinhas.Api.Data;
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
```

### `Controllers/ChatController.cs`
```csharp
using Entrelinhas.Api.Services.Chatbot;
using Microsoft.AspNetCore.Mvc;

namespace Entrelinhas.Api.Controllers;

public sealed record EnviarMensagemRequest(string? Pergunta);

public sealed record FeedbackRequest(bool Util);

// RNF0044 (IA): chat de recomendação, usado pelo perfil cliente.
[ApiController]
[Route("api/clientes/{clienteId:int}/chat")]
public class ChatController : ControllerBase
{
    private readonly ChatService _chat;

    public ChatController(ChatService chat) => _chat = chat;

    [HttpPost("mensagens")]
    public async Task<ActionResult<RespostaChatDto>> Enviar(int clienteId, [FromBody] EnviarMensagemRequest request, CancellationToken ct)
    {
        try
        {
            return Ok(await _chat.EnviarAsync(clienteId, request.Pergunta, ct));
        }
        catch (ValidacaoException ex) { return BadRequest(new { mensagem = ex.Message }); }
        catch (KeyNotFoundException ex) { return NotFound(new { mensagem = ex.Message }); }
    }

    [HttpPost("mensagens/{mensagemId:int}/feedback")]
    public async Task<IActionResult> Avaliar(int clienteId, int mensagemId, [FromBody] FeedbackRequest request, CancellationToken ct)
    {
        try
        {
            await _chat.RegistrarFeedbackAsync(clienteId, mensagemId, request.Util, ct);
            return NoContent();
        }
        catch (KeyNotFoundException ex) { return NotFound(new { mensagem = ex.Message }); }
    }

    [HttpGet("mensagens")]
    public async Task<ActionResult<IReadOnlyList<MensagemChatDto>>> Listar(int clienteId, CancellationToken ct) =>
        Ok(await _chat.ListarAsync(clienteId, ct: ct));
}
```

## Passo C: registro no `Program.cs` e configuração
No `Program.cs`, junto dos outros registros (mesmo estilo), acrescente (e os `using` necessários: `Microsoft.Extensions.Options` e `Entrelinhas.Api.Services.Chatbot`):

```csharp
builder.Services.Configure<OllamaOptions>(builder.Configuration.GetSection("Ollama"));
builder.Services.AddHttpClient<IOllamaClient, OllamaClient>((sp, http) =>
{
    var opcoes = sp.GetRequiredService<IOptions<OllamaOptions>>().Value;
    http.BaseAddress = new Uri(opcoes.BaseUrl);
    http.Timeout = TimeSpan.FromSeconds(opcoes.TimeoutSegundos);
});
builder.Services.AddScoped<ChatService>();
```

No `appsettings.json` (no mesmo arquivo onde já estão as outras seções, como a connection string), acrescente:

```json
"Ollama": {
  "BaseUrl": "http://localhost:11434",
  "Modelo": "entrelinhas-rec-v0",
  "TimeoutSegundos": 120
}
```
(`CandidatosService` já foi registrado no Passo 1; não registre de novo.)

## Passo D: testes
1. No `Entrelinhas.Tests.csproj`, acrescente `Microsoft.EntityFrameworkCore.InMemory` na versão **10.0.11** (mesma dos outros pacotes EF do projeto de testes), com `dotnet add package`.
2. Crie `MascaradorDadosTests.cs` e `ChatServiceTests.cs` no projeto de testes, exatamente como abaixo.

### `MascaradorDadosTests.cs`
```csharp
using Entrelinhas.Api.Services.Chatbot;
using Xunit;

namespace Entrelinhas.Tests;

public class MascaradorDadosTests
{
    [Fact]
    public void Mascara_Email()
    {
        var r = MascaradorDados.Mascarar("me escreve em joao.silva@email.com ok");
        Assert.Equal("me escreve em [DADO REMOVIDO] ok", r.Texto);
        Assert.Equal(1, r.Ocorrencias);
    }

    [Theory]
    [InlineData("meu cpf é 123.456.789-09 certo")]
    [InlineData("meu cpf é 12345678909 certo")]
    public void Mascara_Cpf(string entrada)
    {
        var r = MascaradorDados.Mascarar(entrada);
        Assert.Equal("meu cpf é [DADO REMOVIDO] certo", r.Texto);
        Assert.Equal(1, r.Ocorrencias);
    }

    [Theory]
    [InlineData("liga em (11) 91234-5678 por favor")]
    [InlineData("liga em 11 91234 5678 por favor")]
    public void Mascara_Telefone(string entrada)
    {
        var r = MascaradorDados.Mascarar(entrada);
        Assert.Equal("liga em [DADO REMOVIDO] por favor", r.Texto);
        Assert.Equal(1, r.Ocorrencias);
    }

    [Fact]
    public void Mascara_NumeroDeCartao()
    {
        var r = MascaradorDados.Mascarar("cartão 4111 1111 1111 1111 vence logo");
        Assert.Equal("cartão [DADO REMOVIDO] vence logo", r.Texto);
        Assert.Equal(1, r.Ocorrencias);
    }

    [Fact]
    public void Mascara_Cep()
    {
        var r = MascaradorDados.Mascarar("moro no cep 01310-100 mesmo");
        Assert.Equal("moro no cep [DADO REMOVIDO] mesmo", r.Texto);
        Assert.Equal(1, r.Ocorrencias);
    }

    [Fact]
    public void ContaVariasOcorrencias()
    {
        var r = MascaradorDados.Mascarar("cpf 123.456.789-09 e email a@b.com");
        Assert.Equal(2, r.Ocorrencias);
        Assert.DoesNotContain("123.456", r.Texto);
        Assert.DoesNotContain("a@b.com", r.Texto);
    }

    [Fact]
    public void NaoMexeEmPerguntaNormal()
    {
        const string pergunta = "Quero um livro de terror com menos de 200 páginas, tipo 1984, comprado em 2026-10-05";
        var r = MascaradorDados.Mascarar(pergunta);
        Assert.Equal(pergunta, r.Texto);
        Assert.Equal(0, r.Ocorrencias);
    }

    [Fact]
    public void TextoVazioOuNuloNaoQuebra()
    {
        Assert.Equal(string.Empty, MascaradorDados.Mascarar(null).Texto);
        Assert.Equal(string.Empty, MascaradorDados.Mascarar("").Texto);
    }
}
```

### `ChatServiceTests.cs`
```csharp
using Entrelinhas.Api.Data;
using Entrelinhas.Api.Models;
using Entrelinhas.Api.Services.Chatbot;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Xunit;

namespace Entrelinhas.Tests;

public class ChatServiceTests
{
    private const string RespostaBoa =
        "{\"tipo\":\"recomendacao\",\"resposta\":\"Sugiro {{livro:1}}, uma ótima leitura de Fantasia.\",\"livros\":[1],\"criterios\":{}}";

    // Ollama falso: devolve as respostas na ordem (texto) ou lança a exceção informada.
    // Quando a fila acaba, repete a última.
    private sealed class OllamaFalso : IOllamaClient
    {
        private readonly Queue<object> _respostas;
        public List<(string Modelo, IReadOnlyList<MensagemPrompt> Mensagens, double Temperatura)> Chamadas { get; } = new();

        public OllamaFalso(params object[] respostas) => _respostas = new Queue<object>(respostas);

        public Task<string> ConversarAsync(string modelo, IReadOnlyList<MensagemPrompt> mensagens, double temperatura, CancellationToken ct = default)
        {
            Chamadas.Add((modelo, mensagens, temperatura));
            var proxima = _respostas.Count > 1 ? _respostas.Dequeue() : _respostas.Peek();
            if (proxima is Exception ex) throw ex;
            return Task.FromResult((string)proxima);
        }
    }

    private static Livro NovoLivro(int id, string titulo, string autor, string categoria, int paginas) => new()
    {
        Id = id, Codigo = $"L{id}", Titulo = titulo, Autor = autor, Categoria = categoria, NumeroPaginas = paginas,
        Sinopse = "Sinopse", Ativo = true, QuantidadeEstoque = 10, PrecoVenda = 50m
    };

    private static (ChatService Servico, ApplicationDbContext Db, OllamaFalso Ollama) Criar(params object[] respostasDoOllama)
    {
        var opcoes = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new ApplicationDbContext(opcoes);

        db.Clientes.Add(new Cliente { Id = 1, Codigo = "C001", Nome = "Cliente Teste", Ativo = true });
        db.Clientes.Add(new Cliente { Id = 2, Codigo = "C002", Nome = "Outro Cliente", Ativo = true });
        db.Livros.AddRange(
            NovoLivro(1, "O Hobbit", "J.R.R. Tolkien", "Fantasia", 310),
            NovoLivro(2, "A Sociedade do Anel", "J.R.R. Tolkien", "Fantasia", 576),
            NovoLivro(3, "Drácula", "Bram Stoker", "Terror", 352));
        db.SaveChanges();

        var ollama = new OllamaFalso(respostasDoOllama);
        var servico = new ChatService(db, new CandidatosService(db), ollama, Options.Create(new OllamaOptions()));
        return (servico, db, ollama);
    }

    [Fact]
    public async Task Enviar_RespostaValidaNaPrimeiraTentativa()
    {
        var (servico, db, ollama) = Criar(RespostaBoa);

        var r = await servico.EnviarAsync(1, "Qual livro você me indica?");

        Assert.Equal("Sugiro O Hobbit, de J.R.R. Tolkien, uma ótima leitura de Fantasia.", r.Texto);
        Assert.Equal("recomendacao", r.Tipo);
        Assert.Equal(1, Assert.Single(r.Livros).Id);
        Assert.Single(ollama.Chamadas);

        Assert.Equal(2, db.MensagensChat.Count());
        var assistente = db.MensagensChat.Single(m => m.Papel == PapelMensagem.Assistente);
        Assert.Equal(1, assistente.Tentativas);
        Assert.Equal("ok", assistente.ResultadoValidacao);
        Assert.Equal(RespostaBoa, assistente.SaidaBruta);
        Assert.Contains("Cliente: C001", assistente.ContextoJson);
        Assert.Equal(new[] { 1 }, assistente.LivroIds);
    }

    [Fact]
    public async Task Enviar_RespostaInvalidaGeraNovaTentativaComTemperaturaMenor()
    {
        var (servico, db, ollama) = Criar("isso não é json", RespostaBoa);

        var r = await servico.EnviarAsync(1, "Qual livro você me indica?");

        Assert.Equal("recomendacao", r.Tipo);
        Assert.Equal(new[] { 0.2, 0.0 }, ollama.Chamadas.Select(c => c.Temperatura));
        Assert.Equal(2, db.MensagensChat.Single(m => m.Papel == PapelMensagem.Assistente).Tentativas);
    }

    [Fact]
    public async Task Enviar_DuasRespostasInvalidasDevolvemMensagemPadraoERegistramOMotivo()
    {
        var (servico, db, _) = Criar("lixo");

        var r = await servico.EnviarAsync(1, "Qual livro você me indica?");

        Assert.Equal(ChatService.MensagemPadraoFalha, r.Texto);
        Assert.Null(r.Tipo);
        Assert.Empty(r.Livros);
        var assistente = db.MensagensChat.Single(m => m.Papel == PapelMensagem.Assistente);
        Assert.StartsWith("R1:", assistente.ResultadoValidacao);
        Assert.Equal("lixo", assistente.SaidaBruta);
        Assert.Equal(2, assistente.Tentativas);
    }

    [Fact]
    public async Task Enviar_OllamaForaDoArDevolveMensagemAmigavelSemNovaTentativa()
    {
        var (servico, db, ollama) = Criar(new OllamaIndisponivelException("tempo esgotado"));

        var r = await servico.EnviarAsync(1, "Qual livro você me indica?");

        Assert.Equal(ChatService.MensagemIndisponivel, r.Texto);
        Assert.Single(ollama.Chamadas);
        Assert.StartsWith("ollama:", db.MensagensChat.Single(m => m.Papel == PapelMensagem.Assistente).ResultadoValidacao);
    }

    [Fact]
    public async Task Enviar_MascaraDadosPessoaisAntesDoModeloEDoBanco()
    {
        var (servico, db, ollama) = Criar(RespostaBoa);

        await servico.EnviarAsync(1, "Meu CPF é 123.456.789-09, qual livro você indica?");

        var promptEnviado = ollama.Chamadas[0].Mensagens[1].Content;
        Assert.DoesNotContain("123.456.789-09", promptEnviado);
        Assert.Contains("[DADO REMOVIDO]", promptEnviado);
        var perguntaGravada = db.MensagensChat.Single(m => m.Papel == PapelMensagem.Cliente);
        Assert.DoesNotContain("123.456.789-09", perguntaGravada.Texto);
        Assert.Contains("[DADO REMOVIDO]", perguntaGravada.Texto);
    }

    [Fact]
    public async Task Enviar_UsaAVersaoAtivaDoModeloERegistraQualFoi()
    {
        var (servico, db, ollama) = Criar(RespostaBoa);
        var versao = new VersaoModelo { Nome = "entrelinhas-rec:v1", Ativa = true, Aprovada = true, DataCriacao = DateTime.UtcNow, HashDataset = "abc" };
        db.VersoesModelo.Add(versao);
        db.SaveChanges();

        await servico.EnviarAsync(1, "Qual livro você me indica?");

        Assert.Equal("entrelinhas-rec:v1", ollama.Chamadas[0].Modelo);
        Assert.Equal(versao.Id, db.MensagensChat.Single(m => m.Papel == PapelMensagem.Assistente).VersaoModeloId);
    }

    [Fact]
    public async Task Enviar_SemVersaoAtivaUsaOModeloPadrao()
    {
        var (servico, _, ollama) = Criar(RespostaBoa);

        await servico.EnviarAsync(1, "Qual livro você me indica?");

        Assert.Equal(new OllamaOptions().Modelo, ollama.Chamadas[0].Modelo);
    }

    [Fact]
    public async Task Enviar_PerguntaVaziaOuLongaDemaisEhRejeitada()
    {
        var (servico, _, _) = Criar(RespostaBoa);

        await Assert.ThrowsAsync<ValidacaoException>(() => servico.EnviarAsync(1, "   "));
        await Assert.ThrowsAsync<ValidacaoException>(() => servico.EnviarAsync(1, new string('a', PromptBuilder.MaximoPergunta + 1)));
    }

    [Fact]
    public async Task Enviar_ClienteInexistente()
    {
        var (servico, _, _) = Criar(RespostaBoa);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => servico.EnviarAsync(999, "Qual livro você me indica?"));
    }

    [Fact]
    public async Task Feedback_ReavaliarAlteraAAvaliacaoExistente()
    {
        var (servico, db, _) = Criar(RespostaBoa);
        var r = await servico.EnviarAsync(1, "Qual livro você me indica?");

        await servico.RegistrarFeedbackAsync(1, r.MensagemId, true);
        await servico.RegistrarFeedbackAsync(1, r.MensagemId, false);

        var feedback = Assert.Single(db.FeedbacksResposta.ToList());
        Assert.False(feedback.Util);
    }

    [Fact]
    public async Task Feedback_NaoAvaliaRespostaDeOutroCliente()
    {
        var (servico, _, _) = Criar(RespostaBoa);
        var r = await servico.EnviarAsync(1, "Qual livro você me indica?");

        await Assert.ThrowsAsync<KeyNotFoundException>(() => servico.RegistrarFeedbackAsync(2, r.MensagemId, true));
    }

    [Fact]
    public async Task Listar_DevolveAConversaComLivrosEAvaliacao()
    {
        var (servico, _, _) = Criar(RespostaBoa);
        var r = await servico.EnviarAsync(1, "Qual livro você me indica?");

        var antes = await servico.ListarAsync(1);
        await servico.RegistrarFeedbackAsync(1, r.MensagemId, true);
        var depois = await servico.ListarAsync(1);

        Assert.Equal(new[] { "cliente", "assistente" }, antes.Select(m => m.Papel));
        Assert.Equal(1, Assert.Single(antes[1].Livros).Id);
        Assert.Null(antes[1].Util);
        Assert.True(depois[1].Util);
    }
}
```

## Passo E: verificar
1. `dotnet build Entrelinhas.sln --no-incremental`. Esperado: 0 erros e só os CS8618 antigos dos DTOs como avisos.
2. `dotnet test`. Esperado: **95 testes aprovados** (73 anteriores + 10 do mascarador + 12 do chat). Se o `ChatServiceTests` falhar por limitação do provedor InMemory (e não por lógica), me diga qual teste e por quê, **antes** de trocar a abordagem.
3. Não é necessária migration: as 4 tabelas já existem.

## Ao final, me entregue
- Arquivos criados e alterados (caminhos reais), incluindo a edição do Passo A e o `Program.cs`/`appsettings`.
- Resultado do build e dos testes.
- Qualquer ajuste que você tenha feito e por quê (principalmente no controller e nos `using`).
- As rotas finais do chat (método e caminho), para eu usar no frontend.
- Deixe tudo no working tree, sem commit.
