using System.Text.Json;
using Entrelinhas.Api.Data;
using Entrelinhas.Api.Models;
using Entrelinhas.Api.Services.Chatbot;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Xunit;

namespace Entrelinhas.Tests;

// "Me indica outro": os livros das 2 últimas respostas saem dos candidatos recomendáveis daquela pergunta
public class VariacaoRecomendacaoTests
{
    private const string ForaDoTema = "{\"tipo\":\"fora_do_tema\",\"resposta\":\"Eu ajudo com livros da Entrelinhas. Quer uma indicação?\",\"livros\":[],\"criterios\":{}}";

    private static string Recomenda(int id) =>
        $"{{\"tipo\":\"recomendacao\",\"resposta\":\"Sugiro {{{{livro:{id}}}}}.\",\"livros\":[{id}],\"criterios\":{{}}}}";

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

    // 10 livros de Fantasia, sem vendas: os candidatos saem na ordem dos Ids (1 a 8)
    private static (ChatService Servico, ApplicationDbContext Db) Criar(OllamaFalso ollama, int livros = 10)
    {
        var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.Clientes.Add(new Cliente { Id = 1, Codigo = "C001", Nome = "Cliente", Ativo = true });
        db.Clientes.Add(new Cliente { Id = 2, Codigo = "C002", Nome = "Outro", Ativo = true });
        for (var i = 1; i <= livros; i++)
        {
            db.Livros.Add(new Livro
            {
                Id = i, Codigo = $"L{i}", Titulo = i == 1 ? "O Hobbit" : $"Volume Fantastico {i}", Autor = $"Autora {i}",
                Categoria = "Fantasia", NumeroPaginas = 200 + i, Sinopse = "Sinopse", Ativo = true, QuantidadeEstoque = 5, PrecoVenda = 40m
            });
        }
        db.SaveChanges();
        return (new ChatService(db, new CandidatosService(db), ollama, Options.Create(new OllamaOptions())), db);
    }

    private static string PromptGravado(ApplicationDbContext db, int clienteId)
    {
        var m = db.MensagensChat.Where(x => x.ClienteId == clienteId && x.Papel == PapelMensagem.Assistente).OrderBy(x => x.Id).ToList().Last();
        using var doc = JsonDocument.Parse(m.ContextoJson!);
        return doc.RootElement[1].GetProperty("content").GetString()!;
    }

    private static List<int> Candidatos(string prompt)
    {
        var linhas = prompt.Split('\n');
        var inicio = Array.IndexOf(linhas, "Candidatos:");
        return inicio < 0 ? new List<int>() :
            linhas.Skip(inicio + 1).TakeWhile(l => l.StartsWith("- id ")).Select(l => int.Parse(l.Split(' ')[2])).ToList();
    }

    // ---------- Funções puras ----------

    [Theory]
    [InlineData("Me indica outro?", true)]
    [InlineData("Quero OUTRA opção", true)]
    [InlineData("Tem algo diferente?", true)]
    [InlineData("Me mostra mais opções", true)]
    [InlineData("Tem mais alguma sugestão?", true)]
    [InlineData("Quero algo novo", true)]
    [InlineData("Outros títulos?", true)]
    [InlineData("Outrora eu lia muito", false)]        // "outros/outro" só como palavra inteira
    [InlineData("Delete isso", false)]
    [InlineData("Me indica um livro de fantasia", false)]
    public void PedidoDeVariacao_ReconheceSoPalavrasInteiras(string pergunta, bool esperado)
    {
        Assert.Equal(esperado, SelecaoLivros.PedidoDeVariacao(pergunta));
    }

    [Fact]
    public void ComVariacao_ExclusaoQueZerariaOsCandidatosEhIgnorada()
    {
        var catalogo = new[] { new LivroResumo(1, "Unico", "Autora", "Fantasia", 200, "S", true) };
        var perfil = PerfilLeitor.Criar(Array.Empty<PreferenciaCliente>(), Array.Empty<LivroResumo>());

        var r = SelecaoLivros.SelecionarRecomendaveisComVariacao(catalogo, new HashSet<int>(), "Me indica outro?", perfil,
            new Dictionary<int, int>(), new[] { 1 });

        Assert.Equal(new[] { 1 }, r.Select(l => l.Id));
    }

    // ---------- No chat ----------

    [Fact]
    public async Task ExcluiOsLivrosDasUltimasDuasRespostasSoComAExpressao()
    {
        var (servico, db) = Criar(new OllamaFalso(Recomenda(1), Recomenda(2), ForaDoTema));
        await servico.EnviarAsync(1, "Qual livro você me indica?");
        await servico.EnviarAsync(1, "Me indica um livro?");

        await servico.EnviarAsync(1, "Me indica outro?");

        // O ContextoJson gravado reflete a lista reduzida (e completada pelos próximos)
        Assert.Equal(new[] { 3, 4, 5, 6, 7, 8, 9, 10 }, Candidatos(PromptGravado(db, 1)));
    }

    [Fact]
    public async Task SemAExpressaoNadaMuda()
    {
        var (servico, db) = Criar(new OllamaFalso(Recomenda(1), ForaDoTema));
        await servico.EnviarAsync(1, "Qual livro você me indica?");

        await servico.EnviarAsync(1, "Me indica um livro?");

        Assert.Equal(new[] { 1, 2, 3, 4, 5, 6, 7, 8 }, Candidatos(PromptGravado(db, 1)));
    }

    [Fact]
    public async Task NaoExcluiOLivroDeRespostasMaisAntigasQueAsDuasUltimas()
    {
        var (servico, db) = Criar(new OllamaFalso(Recomenda(1), Recomenda(2), Recomenda(3), ForaDoTema));
        await servico.EnviarAsync(1, "Qual livro você me indica?");
        await servico.EnviarAsync(1, "Me indica um livro?");
        await servico.EnviarAsync(1, "Pode me sugerir uma leitura?");

        await servico.EnviarAsync(1, "Me indica outro?");

        var candidatos = Candidatos(PromptGravado(db, 1));
        Assert.Contains(1, candidatos);              // 3ª resposta mais recente: não conta
        Assert.DoesNotContain(2, candidatos);
        Assert.DoesNotContain(3, candidatos);
    }

    [Fact]
    public async Task ExclusaoQueZerariaOsCandidatosEhIgnoradaNoChat()
    {
        var (servico, db) = Criar(new OllamaFalso(Recomenda(1), ForaDoTema), livros: 1);
        await servico.EnviarAsync(1, "Qual livro você me indica?");

        await servico.EnviarAsync(1, "Tem algo diferente?");

        Assert.Equal(new[] { 1 }, Candidatos(PromptGravado(db, 1)));
    }

    [Fact]
    public async Task LivroCitadoNaPerguntaContinuaDisponivel()
    {
        var (servico, db) = Criar(new OllamaFalso(Recomenda(1), ForaDoTema));
        await servico.EnviarAsync(1, "Qual livro você me indica?");

        await servico.EnviarAsync(1, "Quero outro parecido com O Hobbit.");

        var prompt = PromptGravado(db, 1);
        Assert.Contains("Livros citados na pergunta:\n- id 1 | O Hobbit", prompt); // 4.1 não é afetado
        Assert.DoesNotContain(1, Candidatos(prompt));                              // 4.2 sem o livro já indicado
    }

    [Fact]
    public async Task MensagemDeOutroClienteNaoConta()
    {
        var (servico, db) = Criar(new OllamaFalso(Recomenda(1), ForaDoTema));
        await servico.EnviarAsync(2, "Qual livro você me indica?"); // o OUTRO cliente recebeu o livro 1

        await servico.EnviarAsync(1, "Me indica outro?");

        Assert.Contains(1, Candidatos(PromptGravado(db, 1)));
    }

    [Fact]
    public async Task AvaliacaoManualNaoUsaHistorico()
    {
        var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        await new ChatbotSeeder(db).ExecutarAsync();
        var csv = Path.Combine(Path.GetTempPath(), $"avaliacao-{Guid.NewGuid()}.csv");
        File.WriteAllText(csv, AvaliacaoManual.Cabecalho + "\nS001;Me indica outro?;recomendacao\n");
        try
        {
            var sem = new OllamaFalso(ForaDoTema);
            await new AvaliadorManual(db, new CandidatosService(db), sem).AvaliarAsync(csv, "teste");
            var antes = Candidatos(sem.Prompts[0]);

            // Uma resposta anterior com o 1º candidato não muda a avaliação
            var s001 = db.Clientes.Single(c => c.Codigo == "S001").Id;
            db.MensagensChat.Add(new MensagemChat
            {
                ClienteId = s001, Papel = PapelMensagem.Assistente, Texto = "x", LivroIds = new List<int> { antes[0] },
                ResultadoValidacao = "ok", Tentativas = 1, DataCriacao = DateTime.UtcNow
            });
            db.SaveChanges();
            var com = new OllamaFalso(ForaDoTema);
            await new AvaliadorManual(db, new CandidatosService(db), com).AvaliarAsync(csv, "teste");

            Assert.Equal(antes, Candidatos(com.Prompts[0]));
        }
        finally
        {
            File.Delete(csv);
        }
    }
}
