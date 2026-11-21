using System.Text.Json;
using Entrelinhas.Api.Data;
using Entrelinhas.Api.Models;
using Entrelinhas.Api.Services.Chatbot;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Xunit;

namespace Entrelinhas.Tests;

// "E tem estoque desse livro?" depois de uma recomendação: o livro da última resposta entra como citado
public class ReferenciaLivroAnteriorTests
{
    private const string UmLivro = "{\"tipo\":\"recomendacao\",\"resposta\":\"Sugiro {{livro:1}}, uma ótima leitura de Fantasia.\",\"livros\":[1],\"criterios\":{}}";
    private const string DoisLivros = "{\"tipo\":\"recomendacao\",\"resposta\":\"Sugiro {{livro:1}} e {{livro:2}}, ótimas leituras de Fantasia.\",\"livros\":[1,2],\"criterios\":{}}";
    private const string ForaDoTema = "{\"tipo\":\"fora_do_tema\",\"resposta\":\"Eu ajudo com livros da Entrelinhas. Quer uma indicação?\",\"livros\":[],\"criterios\":{}}";
    private const string DuvidaLivro1 = "{\"tipo\":\"duvida\",\"resposta\":\"Sim, {{livro:1}} está disponível.\",\"livros\":[1],\"criterios\":{}}";
    private const string BlocoCitados = "Livros citados na pergunta:";

    private sealed class OllamaFalso : IOllamaClient
    {
        private readonly Queue<string> _respostas;
        public List<string> Prompts { get; } = new();

        public OllamaFalso(params string[] respostas) => _respostas = new Queue<string>(respostas);

        public Task<string> ConversarAsync(string modelo, IReadOnlyList<MensagemPrompt> mensagens, double temperatura, CancellationToken ct = default)
        {
            Prompts.Add(mensagens[1].Content);
            return Task.FromResult(_respostas.Count > 1 ? _respostas.Dequeue() : _respostas.Peek());
        }
    }

    private static Livro NovoLivro(int id, string titulo, string autor, string categoria, int paginas) => new()
    {
        Id = id, Codigo = $"L{id}", Titulo = titulo, Autor = autor, Categoria = categoria, NumeroPaginas = paginas,
        Sinopse = "Sinopse", Ativo = true, QuantidadeEstoque = 10, PrecoVenda = 50m
    };

    private static (ChatService Servico, ApplicationDbContext Db) Criar(OllamaFalso ollama)
    {
        var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.Clientes.Add(new Cliente { Id = 1, Codigo = "C001", Nome = "Cliente", Ativo = true });
        db.Clientes.Add(new Cliente { Id = 2, Codigo = "C002", Nome = "Outro", Ativo = true });
        db.Livros.AddRange(
            NovoLivro(1, "O Hobbit", "J.R.R. Tolkien", "Fantasia", 310),
            NovoLivro(2, "A Sociedade do Anel", "J.R.R. Tolkien", "Fantasia", 576),
            NovoLivro(3, "Drácula", "Bram Stoker", "Terror", 352));
        db.SaveChanges();
        return (new ChatService(db, new CandidatosService(db), ollama, Options.Create(new OllamaOptions())), db);
    }

    // O prompt do usuário gravado na ÚLTIMA resposta do assistente
    private static string PromptGravado(ApplicationDbContext db, int clienteId)
    {
        var m = db.MensagensChat.Where(x => x.ClienteId == clienteId && x.Papel == PapelMensagem.Assistente).OrderBy(x => x.Id).ToList().Last();
        using var doc = JsonDocument.Parse(m.ContextoJson!);
        return doc.RootElement[1].GetProperty("content").GetString()!;
    }

    [Fact]
    public async Task UsaOLivroDaUltimaRespostaQuandoEleEhUnico()
    {
        var (servico, db) = Criar(new OllamaFalso(UmLivro, DuvidaLivro1));
        await servico.EnviarAsync(1, "Qual livro você me indica?");

        var r = await servico.EnviarAsync(1, "E tem estoque desse livro?");

        // O ContextoJson gravado tem o livro no bloco de citados, no formato normal
        Assert.Contains($"{BlocoCitados}\n- id 1 | O Hobbit | J.R.R. Tolkien | Fantasia | 310 págs | disponível: sim", PromptGravado(db, 1));
        // Com o livro citado, a dúvida sobre ele passa no validador (R7)
        Assert.Equal("duvida", r.Tipo);
        Assert.Equal("ok", db.MensagensChat.Where(m => m.Papel == PapelMensagem.Assistente).OrderBy(m => m.Id).ToList().Last().ResultadoValidacao);
        // A pergunta não é alterada
        Assert.Contains(db.MensagensChat.ToList(), m => m.Papel == PapelMensagem.Cliente && m.Texto == "E tem estoque desse livro?");
        Assert.EndsWith("Pergunta: E tem estoque desse livro?", PromptGravado(db, 1));
    }

    [Theory]
    [InlineData(ForaDoTema)]   // 0 livros na última resposta
    [InlineData(DoisLivros)]   // 2 livros: ambíguo
    public async Task IgnoraQuandoAUltimaRespostaNaoTemExatamenteUmLivro(string primeira)
    {
        var (servico, db) = Criar(new OllamaFalso(primeira, ForaDoTema));
        await servico.EnviarAsync(1, "Qual livro você me indica?");

        await servico.EnviarAsync(1, "E tem estoque desse livro?");

        Assert.DoesNotContain(BlocoCitados, PromptGravado(db, 1));
    }

    [Fact]
    public async Task NaoAgeSeAPerguntaJaCitaUmLivro()
    {
        var (servico, db) = Criar(new OllamaFalso(UmLivro, ForaDoTema));
        await servico.EnviarAsync(1, "Qual livro você me indica?");

        await servico.EnviarAsync(1, "E Drácula, tem estoque desse livro?");

        var prompt = PromptGravado(db, 1);
        Assert.Contains($"{BlocoCitados}\n- id 3 | Drácula", prompt);
        Assert.DoesNotContain("- id 1 | O Hobbit | J.R.R. Tolkien | Fantasia | 310 págs | disponível", prompt);
    }

    [Theory]
    [InlineData("E tem estoque?")]                 // sem expressão de referência
    [InlineData("Tem mais desse tipo de livro?")]  // parecida, mas não é "desse livro"
    [InlineData("Esse é bom?")]
    public async Task NaoAgeSemAExpressaoDeReferencia(string pergunta)
    {
        var (servico, db) = Criar(new OllamaFalso(UmLivro, ForaDoTema));
        await servico.EnviarAsync(1, "Qual livro você me indica?");

        await servico.EnviarAsync(1, pergunta);

        Assert.DoesNotContain(BlocoCitados, PromptGravado(db, 1));
    }

    [Fact]
    public async Task NaoAgeSemMensagemAnteriorNemComAMensagemDeOutroCliente()
    {
        var (servico, db) = Criar(new OllamaFalso(UmLivro, ForaDoTema));
        await servico.EnviarAsync(2, "Qual livro você me indica?"); // o OUTRO cliente recebeu 1 livro

        await servico.EnviarAsync(1, "E tem estoque desse livro?");

        Assert.DoesNotContain(BlocoCitados, PromptGravado(db, 1));
    }

    [Theory]
    [InlineData("E tem estoque desse livro?", true)]
    [InlineData("Esse título é bom?", true)]
    [InlineData("Me fala mais DELE!", true)]
    [InlineData("O que tem nele de especial?", true)]
    [InlineData("Neste livro tem romance?", true)]
    [InlineData("Tem mais desse tipo de livro?", false)]
    [InlineData("Quero um livro de fantasia.", false)]
    [InlineData("Delete isso", false)]   // "dele" só como palavra inteira
    public void Expressoes_SaoReconhecidasComoPalavrasInteiras(string pergunta, bool esperado)
    {
        Assert.Equal(esperado, SelecaoLivros.ReferenciaLivroAnterior(pergunta));
    }

    // A avaliação manual não usa histórico: cada pergunta do CSV é independente
    [Fact]
    public async Task AvaliacaoManualNaoUsaOLivroAnterior()
    {
        var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        await new ChatbotSeeder(db).ExecutarAsync();
        var s001 = db.Clientes.Single(c => c.Codigo == "S001").Id;
        db.MensagensChat.Add(new MensagemChat
        {
            ClienteId = s001, Papel = PapelMensagem.Assistente, Texto = "Sugiro O Hobbit.", LivroIds = new List<int> { 1 },
            ResultadoValidacao = "ok", Tentativas = 1, DataCriacao = DateTime.UtcNow
        });
        db.SaveChanges();
        var csv = Path.Combine(Path.GetTempPath(), $"avaliacao-{Guid.NewGuid()}.csv");
        File.WriteAllText(csv, AvaliacaoManual.Cabecalho + "\nS001;E tem estoque desse livro?;duvida\n");
        var ollama = new OllamaFalso(ForaDoTema);

        try
        {
            await new AvaliadorManual(db, new CandidatosService(db), ollama).AvaliarAsync(csv, "teste");
        }
        finally
        {
            File.Delete(csv);
        }

        Assert.NotEmpty(ollama.Prompts);
        Assert.All(ollama.Prompts, p => Assert.DoesNotContain(BlocoCitados, p));
    }
}
