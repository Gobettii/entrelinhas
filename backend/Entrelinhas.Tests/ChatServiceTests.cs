using Entrelinhas.Api.Data;
using Entrelinhas.Api.Exceptions;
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

    // ---------- Sugestão de preferência (Passo 8, critério e) ----------

    private static string Recomendacao(string criterios) =>
        "{\"tipo\":\"recomendacao\",\"resposta\":\"Sugiro {{livro:1}}, uma ótima leitura de Fantasia.\",\"livros\":[1],\"criterios\":" + criterios + "}";

    private static void SalvarPreferencia(ApplicationDbContext db, TipoPreferencia tipo, string valor)
    {
        db.PreferenciasCliente.Add(new PreferenciaCliente
        {
            ClienteId = 1, Tipo = tipo, Valor = valor, Origem = OrigemPreferencia.Perfil, DataCriacao = DateTime.UtcNow
        });
        db.SaveChanges();
    }

    [Fact]
    public async Task Sugestao_RecomendacaoComCategoriaSugereOValorCanonico()
    {
        var (servico, db, _) = Criar(Recomendacao("{\"categoria\":\"fantasia\"}"));

        var r = await servico.EnviarAsync(1, "Quero um livro de fantasia.");

        Assert.Equal("recomendacao", r.Tipo);
        Assert.Equal(new[] { new SugestaoPreferenciaDto("Categoria", "Fantasia") }, r.SugestoesPreferencia);
        Assert.Empty(db.PreferenciasCliente.ToList()); // só sugere, não grava
    }

    [Fact]
    public async Task Sugestao_RecomendacaoSemCriteriosNaoSugere()
    {
        var (servico, _, _) = Criar(RespostaBoa);

        var r = await servico.EnviarAsync(1, "Qual livro você me indica?");

        Assert.Equal("recomendacao", r.Tipo);
        Assert.Empty(r.SugestoesPreferencia);
    }

    [Fact]
    public async Task Sugestao_PreferenciaJaSalvaNaoEhSugerida()
    {
        var (servico, db, _) = Criar(Recomendacao("{\"categoria\":\"Fantasia\"}"));
        SalvarPreferencia(db, TipoPreferencia.Categoria, "Fantasia");

        var r = await servico.EnviarAsync(1, "Quero um livro de fantasia.");

        Assert.Equal("recomendacao", r.Tipo);
        Assert.Empty(r.SugestoesPreferencia);
    }

    [Fact]
    public async Task Sugestao_TipoDiferenteDeRecomendacaoNaoSugere()
    {
        var (servico, _, _) = Criar(
            "{\"tipo\":\"fora_do_tema\",\"resposta\":\"Eu ajudo com livros da Entrelinhas, posso ajudar?\",\"livros\":[],\"criterios\":{\"categoria\":\"Fantasia\"}}");

        var r = await servico.EnviarAsync(1, "Qual é a capital da França?");

        Assert.Equal("fora_do_tema", r.Tipo);
        Assert.Empty(r.SugestoesPreferencia);
    }

    [Fact]
    public async Task Sugestao_CategoriaEAutorNoMaximoDuas()
    {
        var (servico, _, _) = Criar(Recomendacao("{\"categoria\":\"Fantasia\",\"autor\":\"j.r.r. tolkien\"}"));

        var r = await servico.EnviarAsync(1, "Quero fantasia do Tolkien.");

        Assert.Equal(ChatService.MaximoSugestoesPreferencia, r.SugestoesPreferencia.Count);
        Assert.Equal(
            new[] { new SugestaoPreferenciaDto("Categoria", "Fantasia"), new SugestaoPreferenciaDto("Autor", "J.R.R. Tolkien") },
            r.SugestoesPreferencia);
    }

    [Fact]
    public async Task Sugestao_TipoNoLimiteNaoEhSugerido()
    {
        var (servico, db, _) = Criar(Recomendacao("{\"categoria\":\"Fantasia\",\"autor\":\"J.R.R. Tolkien\"}"));
        foreach (var c in new[] { "Terror", "Romance", "Policial", "Clássicos", "Autoajuda" })
            SalvarPreferencia(db, TipoPreferencia.Categoria, c);

        var r = await servico.EnviarAsync(1, "Quero fantasia do Tolkien.");

        Assert.Equal(new[] { new SugestaoPreferenciaDto("Autor", "J.R.R. Tolkien") }, r.SugestoesPreferencia);
    }

    [Fact]
    public async Task Sugestao_FalhaDoModeloNaoSugere()
    {
        var (servico, _, _) = Criar("lixo");

        var r = await servico.EnviarAsync(1, "Quero um livro de fantasia.");

        Assert.Equal(ChatService.MensagemPadraoFalha, r.Texto);
        Assert.Empty(r.SugestoesPreferencia);
    }
}
