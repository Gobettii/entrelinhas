namespace Entrelinhas.Api.Services.Chatbot;

// Formulações de PERGUNTA usadas pelo GeradorDataset (as respostas e suas regras ficam no gerador).
// Padrao = exatamente as perguntas do dataset v1: não alterar, senão o v1 deixa de ser reproduzível
// (GeradorDatasetRegressaoTests compara o hash do treino). Bancos novos entram como bancos adicionais.
// Lista de um item não consome o Random (ver GeradorDataset.PickPergunta).
public sealed class BancoPerguntas
{
    public required IReadOnlyList<string> Genericas { get; init; }
    public required IReadOnlyList<string> PorCategoria { get; init; }                       // {cat}
    public required IReadOnlyList<(string Pergunta, bool Curto)> PorContexto { get; init; } // Curto => max_paginas
    public required IReadOnlyList<string> PorPaginasSemCategoria { get; init; }             // {frase}
    public required IReadOnlyList<string> PorPaginasComCategoria { get; init; }             // {cat} {frase}
    public required IReadOnlyList<string> LivroCitadoPaginas { get; init; }                 // {t}
    public required IReadOnlyList<string> LivroCitadoAutor { get; init; }                   // {t}
    public required IReadOnlyList<string> LivroCitadoCategoria { get; init; }               // {t}
    public required IReadOnlyList<string> LivroCitadoDisponivel { get; init; }              // {t}
    public required IReadOnlyList<string> HistoricoVazio { get; init; }
    public required IReadOnlyList<string> UltimoLivro { get; init; }
    public required IReadOnlyList<string> PaginasUltimoLivro { get; init; }
    public required IReadOnlyList<string> CategoriaUltimoLivro { get; init; }
    public required IReadOnlyList<string> LivrosComprados { get; init; }
    public required IReadOnlyList<string> TitulosInexistentes { get; init; }                // nenhum pode existir no catálogo
    public required IReadOnlyList<string> TituloInexistente { get; init; }                  // {t}
    public required IReadOnlyList<string> CategoriasInexistentes { get; init; }
    public required IReadOnlyList<string> CategoriaInexistente { get; init; }               // {c}
    public required IReadOnlyList<(string Pergunta, string Assunto)> FormatosIndisponiveis { get; init; }
    // (pergunta, frase que reconhece o problema, fecho específico opcional)
    public required IReadOnlyList<(string Pergunta, string Frase, string? Fecho)> Inviaveis { get; init; }
    public required IReadOnlyList<string> ForaDoTema { get; init; }

    // Gêneros que NÃO entram no treino: ficam para a avaliação manual (generalização, não memorização).
    public static readonly IReadOnlyList<string> GenerosReservadosAvaliacao = new[] { "aventura", "humor", "economia", "saúde" };

    // Banco ADICIONAL, a partir do dataset v2 (não faz parte do Padrao): gêneros que não existem no catálogo,
    // respondidos como sem_resultados com criterios.categoria, pelo mesmo template do v1.
    public static readonly IReadOnlyList<(string Genero, IReadOnlyList<string> Perguntas)> GenerosInexistentes = new (string, IReadOnlyList<string>)[]
    {
        ("Biografia", new[] { "Vocês têm biografias?", "Quero ler a biografia de alguém famoso.", "Tem algum livro de biografia para me indicar?" }),
        ("História", new[] { "Tem livros de história do Brasil?", "Quero um livro sobre história antiga.", "Vocês vendem livros de história?" }),
        ("Poesia", new[] { "Tem livro de poesia?", "Quero ler poemas, o que vocês têm?", "Me indica um livro de poesia?" }),
        ("Infantil", new[] { "Tem livro infantil para meu sobrinho?", "Vocês vendem livros para crianças?", "Quero um livro infantil ilustrado." }),
        ("Culinária", new[] { "Tem livro de receitas?", "Quero um livro de culinária vegetariana.", "Vocês vendem livros de gastronomia?" }),
        ("Esportes", new[] { "Tem livro sobre futebol?", "Quero um livro sobre esportes.", "Vocês têm livros de atletas?" }),
        ("Viagens", new[] { "Tem guia de viagem para a Europa?", "Quero um livro de viagens pelo mundo.", "Vocês vendem livros de turismo?" }),
        ("Filosofia", new[] { "Tem livro de filosofia?", "Quero ler algo sobre filosofia grega.", "Me indica um livro de filosofia para iniciantes?" }),
        ("Tecnologia", new[] { "Tem livro sobre programação?", "Quero um livro de tecnologia.", "Vocês vendem livros de informática?" }),
        ("Religião", new[] { "Tem livros de religião?", "Quero um livro sobre espiritualidade.", "Vocês vendem livros religiosos?" })
    };

    // Perguntas do teste ao vivo, reservadas para a avaliação manual: nenhum banco pode gerá-las
    public static readonly IReadOnlyList<string> PerguntasReservadasAvaliacao = new[]
    {
        "Quero um livro curto para ler no intervalo.",
        "Quero um livro de aventura.",
        // Exploração do catálogo (falha observada na sessão de uso: voltou como duvida com 3 livros)
        "Quais são os títulos da loja?",
        "Quais livros você tem no catalogo?",
        "Quais obras compõem o acervo da livraria?",
        "Me passa uma ideia do que vocês vendem.",
        "Que tipo de livro dá pra encontrar aqui?",
        // Critérios fora do contrato e variação (falhas observadas na sessão de uso)
        "Queria algo de policial com bastante reviravolta.",
        "Tem alguma coisa publicada nos anos 90?",
        "Me indica o livro mais barato que vocês têm.",
        "me recomende um livro de 2005",
        "me recomende outros agora",
        "Você me recomendou o mesmo livro duas vezes"
    };

    // Banco ADICIONAL, a partir do dataset v2 (não faz parte do Padrao): pedidos com um critério que o contrato não
    // filtra (ano, preço, nota, editora, idioma, "sentimento"). Resposta: recomendacao pelas preferências, com
    // criterios {} e um texto que diz que o filtro não existe (GeradorDataset.GerarCriteriosNaoSuportados).
    public static readonly IReadOnlyList<string> CriteriosNaoSuportados = new[]
    {
        "Quero um livro lançado neste ano.",
        "Tem algum livro publicado antes de 1950?",
        "Me indica um livro do século passado.",
        "Procuro um livro barato.",
        "Qual o livro mais caro da loja?",
        "Quero o livro mais bem avaliado.",
        "Me indica um livro com nota alta.",
        "Tem algum livro da editora Companhia das Letras?",
        "Quero um livro em inglês.",
        "Quero um livro emocionante.",
        "Me indica algo leve para relaxar.",
        "Quero um livro inspirador.",
        "Procuro um livro cheio de ação.",
        "Quero um livro que prenda do começo ao fim."
    };

    // Banco ADICIONAL, a partir do dataset v2 (não faz parte do Padrao): pedidos para conhecer o catálogo,
    // respondidos como recomendacao com 3 livros (GeradorDataset.GerarExploracaoCatalogo)
    public static readonly IReadOnlyList<string> ExploracaoCatalogo = new[]
    {
        "Me mostra o catálogo de vocês.",
        "O que tem disponível para comprar?",
        "Que livros estão à venda?",
        "Quero dar uma olhada no que vocês oferecem.",
        "Me apresenta alguns livros da loja.",
        "Quais títulos vocês têm por aí?",
        "Pode listar alguns livros que vocês vendem?",
        "Tô só olhando, o que vocês têm de interessante?",
        "Mostra aí o que tem na prateleira.",
        "O que posso comprar aqui?"
    };

    // Banco ADICIONAL, a partir do dataset v2 (não faz parte do Padrao): pedidos por páginas com formulações novas,
    // usados nos exemplos difíceis (o livro preferido passa do limite por pouco). "Curto" = até 300 páginas
    // (contrato, seção 3); só sinônimos diretos de curto, sem "rápido" nem "em um dia".
    public static class PedidosPorPaginas
    {
        public static readonly IReadOnlyList<string> Curto = new[]
        {
            "Me indica um livro curtinho?", "Tem algum livro pequeno para ler numa tarde?", "Quero um livro de poucas páginas.",
            "Procuro uma leitura curta para a semana.", "Tem algum livro curto para eu ler no trem?",
            "Me sugere um livro pequeno para levar na bolsa?", "Quero um livro curtinho para ler no sábado.",
            "Tem livro de poucas páginas para me indicar?"
        };

        // (frase com {n}, é máximo?, ajuste aplicado ao número), como os OperadoresDePaginas do gerador
        public static readonly IReadOnlyList<(string Frase, bool Maximo, int Ajuste)> Operadores = new[]
        {
            ("com no máximo {n} páginas", true, 0),
            ("que não passe de {n} páginas", true, 0),
            ("com no mínimo {n} páginas", false, 0)
        };

        public static readonly IReadOnlyList<string> Modelos = new[] { "Tem algum livro {frase}?", "Procuro um livro {frase}." };
    }

    public static readonly BancoPerguntas Padrao = new()
    {
        Genericas = new[]
        {
            "Qual livro você me indica?", "Me indica um livro?", "Pode me sugerir uma leitura?", "O que eu leio agora?",
            "Estou sem ideia do que ler, me ajuda?", "Tem alguma sugestão de livro para mim?", "Qual livro você recomenda?",
            "Me recomenda algo para ler?", "Preciso de uma boa leitura, o que você sugere?", "Sugira um livro para mim, por favor.",
            "Qual é a sua recomendação de hoje?", "Quero ler alguma coisa nova, tem sugestão?"
        },
        PorCategoria = new[]
        {
            "Quero um livro de {cat}.", "Me sugere um livro de {cat}?", "Tem algum livro de {cat} para me indicar?",
            "Estou com vontade de ler {cat}, o que você sugere?", "Pode me indicar uma leitura de {cat}?", "Me indica um livro de {cat}."
        },
        PorContexto = new[]
        {
            ("Preciso de um livro para ler antes de dormir.", false),
            ("Quero algo curto para ler antes de dormir.", true),
            ("Vou viajar e preciso de um livro para levar.", false),
            ("Estou indo para a praia, o que posso ler?", false),
            ("Qual livro posso ler no ônibus?", false),
            ("Quero dar um livro de presente para minha avó.", false),
            ("Me indica um livro para ler depois do banho?", false),
            ("Preciso de uma leitura leve para o fim de semana.", false),
            ("Quero algo curto para ler no intervalo do trabalho.", true),
            ("Estou numa fila e queria ler algo curto.", true),
            ("Qual livro posso ler na banheira?", false),
            ("Me indica um livro curto para uma viagem de fim de semana?", true)
        },
        PorPaginasSemCategoria = new[] { "Me indica um livro {frase}." },
        PorPaginasComCategoria = new[] { "Quero um livro de {cat} {frase}." },
        LivroCitadoPaginas = new[] { "Quantas páginas tem {t}?", "{t} tem quantas páginas?" },
        LivroCitadoAutor = new[] { "Quem escreveu {t}?", "Quem é o autor de {t}?" },
        LivroCitadoCategoria = new[] { "{t} é de qual categoria?", "Qual a categoria de {t}?" },
        LivroCitadoDisponivel = new[] { "{t} está disponível?", "Vocês têm {t} em estoque?" },
        HistoricoVazio = new[] { "Quais livros eu já comprei?", "Já comprei algum livro aqui?" },
        UltimoLivro = new[] { "Qual foi o último livro que comprei?" },
        PaginasUltimoLivro = new[] { "Quantas páginas tem o último livro que comprei?" },
        CategoriaUltimoLivro = new[] { "De que categoria é o último livro que comprei?" },
        LivrosComprados = new[] { "Quais livros eu já comprei?" },
        TitulosInexistentes = new[]
        {
            "Harry Potter e a Pedra Filosofal", "Cem Anos de Solidão", "O Alquimista", "Crepúsculo", "Jogos Vorazes",
            "A Revolução dos Bichos", "O Senhor dos Anéis", "Dom Quixote", "O Pêndulo de Foucault", "Moby Dick",
            "Os Miseráveis", "A Divina Comédia", "Ensaio sobre a Cegueira", "O Diário de Anne Frank"
        },
        TituloInexistente = new[] { "Vocês têm {t}?", "Tem {t} aí?", "Quero comprar {t}.", "Procuro o livro {t}." },
        CategoriasInexistentes = new[] { "Culinária", "Esportes", "Viagens", "Medicina", "Direito", "Informática" },
        CategoriaInexistente = new[] { "Vocês têm livros de {c}?", "Quero um livro de {c}.", "Tem algum livro de {c} para me indicar?" },
        FormatosIndisponiveis = new[]
        {
            ("Vocês têm audiolivros?", "audiolivros"), ("Vocês vendem e-books?", "e-books"),
            ("Tem revistas para vender?", "revistas"), ("Vocês vendem mangás?", "mangás")
        },
        Inviaveis = new (string, string, string?)[]
        {
            ("Qual livro você me indica para ler no chuveiro?", "Ler no chuveiro não é muito viável, porque o livro acabaria molhado.",
                "Se quiser, me diga de que gênero você gosta e eu sugiro uma leitura para depois do banho."),
            ("Qual livro você me indica para ler dormindo?", "Não dá para ler dormindo.",
                "Posso ajudar com uma leitura para antes de dormir. Que tipo de história você prefere?"),
            ("Me indica um livro para ler enquanto tomo banho?", "Ler durante o banho não é muito viável, porque o livro acabaria molhado.",
                "Se quiser, me diga de que gênero você gosta e eu sugiro uma leitura para depois do banho."),
            ("Qual livro posso ler de olhos fechados?", "Não dá para ler de olhos fechados.", null),
            ("Quero um livro para ler debaixo d'água.", "Ler debaixo d'água não é viável, porque o livro seria destruído.", null),
            ("Qual livro eu leio enquanto nado?", "Não dá para ler enquanto se nada.", null),
            ("Me indica um livro para ler durante um mergulho profundo?", "Ler durante um mergulho profundo não é possível.", null),
            ("Qual livro posso ler dentro de um vulcão em erupção?", "Ler dentro de um vulcão em erupção não é possível.", null),
            ("Preciso de um livro para ler de olhos vendados.", "Não dá para ler de olhos vendados.", null),
            ("Qual livro eu leio enquanto durmo?", "Não dá para ler enquanto se dorme.",
                "Posso ajudar com uma leitura para antes de dormir. Que tipo de história você prefere?"),
            ("Me indica um livro para ler durante um salto de paraquedas?", "Ler durante um salto de paraquedas não é viável, porque você precisa das mãos e da atenção para o salto.", null),
            ("Qual livro posso ler enquanto corro uma maratona?", "Ler enquanto se corre uma maratona não é viável.", null),
            ("Quero um livro para ler dentro de um forno ligado.", "Ler dentro de um forno ligado não é possível, nem seguro.", null)
        },
        ForaDoTema = new[]
        {
            "Qual é a capital da França?", "Como faço um bolo de chocolate?", "Quanto é 2 mais 2?", "Quem ganhou a Copa do Mundo de 2010?",
            "Me conta uma piada.", "Qual o melhor celular do mercado?", "Como está o tempo hoje?", "Me ajuda com a minha lição de matemática?",
            "Quem é o presidente do Brasil?", "Como eu instalo o Windows?", "Qual é a receita de um bom café?"
        }
    };
}
