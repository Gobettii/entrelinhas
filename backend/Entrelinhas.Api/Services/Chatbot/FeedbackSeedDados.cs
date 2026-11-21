namespace Entrelinhas.Api.Services.Chatbot;

// Dados de TESTE do Passo 9 (contrato, seções 6 e 9): histórico de chat com avaliações, sem chamar o Ollama.
// O banco Variado traz formulações diferentes das do banco Padrao (que gerou o dataset v1), para dar
// variedade de linguagem; as respostas saem das mesmas regras e frases do GeradorDataset.
public static class FeedbackSeedDados
{
    public const int Semente = 2026;

    // Proporção de respostas avaliadas como úteis (fora os casos plantados, que são úteis de propósito)
    public const int PercentualUtil = 70;

    // Casos plantados para provar os filtros da exportação (Q1 e Q2 do Passo 9)
    public static readonly IReadOnlyDictionary<string, string> DadoPessoalNaPergunta = new Dictionary<string, string>
    {
        ["S004"] = "Meu e-mail é leitora.teste@exemplo.com.",
        ["S007"] = "Se precisar, me liga no (11) 98765-4321."
    };
    public static readonly IReadOnlySet<string> PremissaInviavelUtil = new HashSet<string> { "S003", "S005" };
    public static readonly IReadOnlySet<string> LivroInexistenteUtil = new HashSet<string> { "S006", "S008" };
    public const string ClienteComPerguntaRepetida = "S009";

    public static readonly BancoPerguntas Variado = new()
    {
        Genericas = new[]
        {
            "O que você sugere que eu leia agora?", "Pode escolher um livro para mim?", "Tô procurando uma leitura nova, alguma dica?",
            "Qual seria uma boa leitura para mim?", "Me ajuda a escolher meu próximo livro?", "Tem alguma indicação de leitura pra mim?"
        },
        PorCategoria = new[]
        {
            "Tô a fim de ler {cat}, tem alguma dica?", "Gostaria de uma indicação de {cat}.",
            "Qual livro de {cat} você escolheria pra mim?", "Me recomenda algo de {cat}?"
        },
        PorContexto = new[]
        {
            ("Vou passar o feriado na casa de campo, o que levo para ler?", false),
            ("Quero algo curto para ler na hora do almoço.", true),
            ("Preciso de uma leitura para a sala de espera do médico.", false),
            ("Me indica algo curto para ler no metrô?", true),
            ("Vou fazer uma viagem longa de avião, o que você sugere?", false),
            ("Quero um livro para ler com calma no domingo.", false)
        },
        PorPaginasSemCategoria = new[] { "Tem algum livro {frase}?", "Procuro uma leitura {frase}." },
        PorPaginasComCategoria = new[] { "Busco um livro de {cat} {frase}.", "Vocês têm {cat} {frase}?" },
        LivroCitadoPaginas = new[] { "Qual o número de páginas de {t}?", "{t} é um livro grande?" },
        LivroCitadoAutor = new[] { "Quem é o escritor de {t}?", "{t} foi escrito por quem?" },
        LivroCitadoCategoria = new[] { "Em que categoria está {t}?", "{t} é de que gênero?" },
        LivroCitadoDisponivel = new[] { "Tem {t} para comprar?", "{t} está em estoque?" },
        HistoricoVazio = new[] { "Eu já fiz alguma compra?", "Tenho algum livro comprado aqui?" },
        UltimoLivro = new[] { "Qual foi minha última compra?", "Lembra qual livro comprei por último?" },
        PaginasUltimoLivro = new[] { "Quanto tem de páginas o livro que comprei por último?", "O último livro que comprei é longo?" },
        CategoriaUltimoLivro = new[] { "Qual o gênero do último livro que comprei?", "Minha última compra foi de que categoria?" },
        LivrosComprados = new[] { "Quais livros já comprei com vocês?", "Me lembra das minhas compras?" },
        TitulosInexistentes = new[]
        {
            "A Menina que Roubava Livros", "Capitães da Areia", "A Hora da Estrela", "O Retrato de Dorian Gray", "Vidas Secas", "Os Sertões"
        },
        TituloInexistente = new[] { "Tem o livro {t} disponível?", "Vocês vendem {t}?", "Gostaria de encomendar {t}." },
        CategoriasInexistentes = new[] { "Jardinagem", "Astronomia", "Fotografia", "Música" },
        CategoriaInexistente = new[] { "Tem alguma coisa de {c} aí?", "Procuro livros sobre {c}." },
        FormatosIndisponiveis = new[]
        {
            ("Vocês vendem quadrinhos?", "quadrinhos"), ("Tem livro em braile?", "livros em braile"), ("Vocês alugam livros?", "aluguel de livros")
        },
        Inviaveis = new (string, string, string?)[]
        {
            ("Qual livro dá para ler enquanto dirijo?", "Ler enquanto se dirige não é seguro, porque a atenção precisa estar no trânsito.", null),
            ("Me indica um livro para ler no escuro total?", "Não dá para ler no escuro total.", null),
            ("Qual livro eu consigo ler andando de bicicleta?", "Ler andando de bicicleta não é viável, nem seguro.", null),
            ("Quero um livro para ler enquanto escalo uma montanha.", "Ler durante uma escalada não é viável, porque você precisa das mãos e da atenção.", null),
            ("Qual livro posso ler dentro da piscina?", "Ler dentro da piscina não é muito viável, porque o livro acabaria molhado.",
                "Se quiser, me diga de que gênero você gosta e eu sugiro uma leitura para depois da piscina.")
        },
        ForaDoTema = new[]
        {
            "Qual a previsão do tempo para amanhã?", "Como troco o pneu do carro?", "Quem descobriu o Brasil?",
            "Me passa uma receita de lasanha?", "Qual time ganhou o último campeonato?", "Como faço para aprender inglês rápido?"
        }
    };
}
