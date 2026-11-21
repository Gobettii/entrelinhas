namespace Entrelinhas.Api.Services.Chatbot;

// Dados FICTÍCIOS de desenvolvimento, usados para treinar e demonstrar o chatbot (RNF0044).
// S001 e S002 são os dois clientes da apresentação: gostos e históricos bem diferentes (cenário 3).
// Ficam FORA do treino (separação por cliente, contrato seção 8).
public sealed record SeedLivro(string Categoria, string Titulo, string Autor, int Paginas, int Ano, string Sinopse, bool Ativo, int Estoque);

public sealed record SeedCompra(string Titulo, string Data);

public sealed record SeedCliente(string Codigo, string Nome, string[] Categorias, string[] Autores, SeedCompra[] Compras);

public static class ChatbotSeedDados
{
    public static readonly string[] ClientesDaApresentacao = { "S001", "S002" };

    public static readonly IReadOnlyList<SeedLivro> Livros = new SeedLivro[]
    {
        new("Fantasia", "O Hobbit", "J.R.R. Tolkien", 310, 1937, "Bilbo Bolseiro deixa o conforto do lar e parte numa aventura com anões em busca de um tesouro guardado por um dragão.", true, 20),
        new("Fantasia", "A Sociedade do Anel", "J.R.R. Tolkien", 576, 1954, "Frodo herda um anel perigoso e forma uma sociedade para destruí-lo antes que o Senhor do Escuro o recupere.", true, 20),
        new("Fantasia", "O Nome do Vento", "Patrick Rothfuss", 662, 2007, "Kvothe, um lendário aventureiro, conta como um órfão talentoso virou mago, músico e alvo de lendas.", true, 15),
        new("Fantasia", "A Guerra dos Tronos", "George R.R. Martin", 592, 1996, "Nobres famílias disputam o Trono de Ferro enquanto uma ameaça antiga desperta no Norte gelado.", true, 18),
        new("Fantasia", "Mistborn: O Império Final", "Brandon Sanderson", 576, 2006, "Em um império de cinzas, uma jovem ladra descobre poderes mágicos e se junta a uma rebelião contra o imortal tirano.", true, 14),
        new("Fantasia", "O Leão, a Feiticeira e o Guarda-Roupa", "C.S. Lewis", 208, 1950, "Quatro irmãos atravessam um guarda-roupa e chegam a Nárnia, terra encantada presa a um inverno eterno.", true, 25),
        new("Fantasia", "Percy Jackson e o Ladrão de Raios", "Rick Riordan", 400, 2005, "Percy descobre ser filho de um deus grego e precisa recuperar o raio roubado de Zeus para evitar uma guerra.", true, 0),
        new("Terror", "It - A Coisa", "Stephen King", 1104, 1986, "Sete amigos enfrentam na infância uma entidade que assume a forma de seus piores medos e voltam adultos para detê-la.", true, 10),
        new("Terror", "O Iluminado", "Stephen King", 464, 1977, "Jack aceita ser zelador de um hotel isolado no inverno, e a presença sinistra do lugar ameaça sua família.", true, 16),
        new("Terror", "Drácula", "Bram Stoker", 352, 1897, "Jonathan Harker visita um misterioso conde da Transilvânia e descobre um vampiro disposto a invadir a Inglaterra.", true, 20),
        new("Terror", "Frankenstein", "Mary Shelley", 280, 1818, "O cientista Victor Frankenstein dá vida a uma criatura e se vê perseguido pelas consequências de sua ambição.", true, 22),
        new("Terror", "O Exorcista", "William Peter Blatty", 400, 1971, "Uma mãe luta para salvar a filha de 12 anos, possuída por uma força maligna, com a ajuda de dois padres.", true, 12),
        new("Terror", "A Assombração da Casa da Colina", "Shirley Jackson", 240, 1959, "Quatro pessoas passam o verão numa casa com fama de assombrada, e o lugar começa a escolher sua vítima.", true, 15),
        new("Terror", "Carrie, a Estranha", "Stephen King", 272, 1974, "Uma adolescente tímida e dominada pela mãe fanática descobre poderes telecinéticos e sofre uma humilhação.", false, 0),
        new("Ficção Científica", "Duna", "Frank Herbert", 688, 1965, "Paul Atreides assume o destino de sua família no deserto de Arrakis, único lugar onde nasce a especiaria mais valiosa.", true, 18),
        new("Ficção Científica", "Neuromancer", "William Gibson", 320, 1984, "Um hacker decadente é contratado para uma invasão que envolve inteligências artificiais e o ciberespaço.", true, 14),
        new("Ficção Científica", "Fundação", "Isaac Asimov", 256, 1951, "Um matemático prevê a queda do Império Galáctico e cria uma fundação para encurtar milênios de barbárie.", true, 17),
        new("Ficção Científica", "1984", "George Orwell", 416, 1949, "Winston vive sob o olhar do Grande Irmão e arrisca tudo ao desafiar o Partido que controla fatos e pensamentos.", true, 30),
        new("Ficção Científica", "Admirável Mundo Novo", "Aldous Huxley", 312, 1932, "Numa sociedade que troca a liberdade pela felicidade programada, um homem criado fora dela questiona o sistema.", true, 19),
        new("Ficção Científica", "O Guia do Mochileiro das Galáxias", "Douglas Adams", 208, 1979, "Pouco antes de a Terra ser demolida, Arthur Dent foge pelo espaço com um amigo alienígena e um guia muito útil.", true, 21),
        new("Ficção Científica", "Eu, Robô", "Isaac Asimov", 320, 1950, "Contos sobre robôs e as três leis da robótica, contados pela psicóloga que acompanhou sua evolução.", true, 16),
        new("Policial", "Assassinato no Expresso do Oriente", "Agatha Christie", 256, 1934, "Preso por uma nevasca num trem de luxo, o detetive Hercule Poirot investiga um assassinato com muitos suspeitos.", true, 20),
        new("Policial", "O Código Da Vinci", "Dan Brown", 480, 2003, "Um professor de simbologia é arrastado por um assassinato no Louvre e por um segredo guardado há séculos.", true, 25),
        new("Policial", "Garota Exemplar", "Gillian Flynn", 424, 2012, "No dia do aniversário de casamento, Amy desaparece, e todas as suspeitas recaem sobre o marido.", true, 15),
        new("Policial", "O Silêncio dos Inocentes", "Thomas Harris", 368, 1988, "Uma agente do FBI pede ajuda ao brilhante e perigoso Hannibal Lecter para capturar um serial killer.", true, 13),
        new("Policial", "Um Estudo em Vermelho", "Arthur Conan Doyle", 176, 1887, "Sherlock Holmes e o dr. Watson se conhecem e investigam um misterioso crime numa casa abandonada em Londres.", true, 18),
        new("Policial", "O Cão dos Baskerville", "Arthur Conan Doyle", 224, 1902, "Holmes investiga a lenda de um cão sobrenatural que assombra uma família nos pântanos de Dartmoor.", true, 17),
        new("Policial", "E Não Sobrou Nenhum", "Agatha Christie", 272, 1939, "Dez desconhecidos são convidados para uma ilha, e um por um começa a morrer, seguindo uma antiga cantiga.", true, 19),
        new("Romance", "Orgulho e Preconceito", "Jane Austen", 424, 1813, "Elizabeth Bennet e o orgulhoso sr. Darcy precisam superar as primeiras impressões e as pressões da sociedade.", true, 24),
        new("Romance", "Dom Casmurro", "Machado de Assis", 256, 1899, "Bentinho relembra a paixão por Capitu e a dúvida que consumiu seu casamento: teria ela o traído?", true, 26),
        new("Romance", "A Culpa é das Estrelas", "John Green", 288, 2012, "Hazel e Gus, jovens que enfrentam o câncer, vivem uma história de amor marcada por humor e perdas.", true, 28),
        new("Romance", "Como Eu Era Antes de Você", "Jojo Moyes", 320, 2012, "Louisa aceita o emprego de cuidadora de um homem tetraplégico, e os dois transformam a vida um do outro.", true, 17),
        new("Romance", "Jane Eyre", "Charlotte Brontë", 592, 1847, "Órfã e independente, Jane se torna governanta numa mansão misteriosa e se apaixona pelo patrão.", true, 12),
        new("Romance", "O Morro dos Ventos Uivantes", "Emily Brontë", 368, 1847, "A paixão destrutiva entre Heathcliff e Catherine atravessa gerações nas charnecas da Inglaterra.", true, 14),
        new("Clássicos", "O Pequeno Príncipe", "Antoine de Saint-Exupéry", 96, 1943, "Um piloto perdido no deserto conhece um menino de outro planeta que lhe ensina sobre amizade e o essencial.", true, 40),
        new("Clássicos", "A Metamorfose", "Franz Kafka", 96, 1915, "Gregor Samsa acorda transformado em um inseto gigante e vê a família se afastar dele.", true, 22),
        new("Clássicos", "O Velho e o Mar", "Ernest Hemingway", 128, 1952, "Um velho pescador cubano trava uma luta de três dias com um enorme marlim no mar aberto.", true, 20),
        new("Clássicos", "Memórias Póstumas de Brás Cubas", "Machado de Assis", 256, 1881, "Brás Cubas narra sua vida depois de morto, com ironia e humor ácido sobre a sociedade do século XIX.", true, 23),
        new("Clássicos", "Grande Sertão: Veredas", "João Guimarães Rosa", 624, 1956, "O ex-jagunço Riobaldo conta sua vida de lutas, amor e pacto no sertão, numa linguagem inventiva.", true, 10),
        new("Clássicos", "O Cortiço", "Aluísio Azevedo", 272, 1890, "A vida dos moradores de um cortiço carioca revela a ambição, a miséria e as desigualdades do Rio antigo.", true, 18),
        new("Autoajuda", "Hábitos Atômicos", "James Clear", 320, 2018, "Um método prático para criar bons hábitos e abandonar os ruins com pequenas mudanças diárias.", true, 35),
        new("Autoajuda", "O Poder do Hábito", "Charles Duhigg", 408, 2012, "Explica como os hábitos funcionam no cérebro e como transformá-los na vida pessoal e profissional.", true, 19),
        new("Autoajuda", "Mindset", "Carol Dweck", 312, 2006, "A psicóloga mostra como a mentalidade de crescimento influencia o aprendizado, o trabalho e os relacionamentos.", true, 18),
        new("Autoajuda", "A Sutil Arte de Ligar o F*da-se", "Mark Manson", 224, 2016, "Uma abordagem direta e bem-humorada sobre escolher o que importa e aceitar as limitações.", true, 22),
        new("Autoajuda", "Pai Rico, Pai Pobre", "Robert Kiyosaki", 336, 1997, "O autor compara a visão de dois pais sobre dinheiro e apresenta lições de educação financeira.", true, 27),
        new("Autoajuda", "O Homem Mais Rico da Babilônia", "George S. Clason", 160, 1926, "Parábolas ambientadas na antiga Babilônia ensinam princípios simples para poupar e multiplicar o dinheiro.", true, 31),
    };

    public static readonly IReadOnlyList<SeedCliente> Clientes = new SeedCliente[]
    {
        new("S001", "Ana Beatriz Souza", new[] { "Fantasia", "Ficção Científica" }, new string[] {  }, new SeedCompra[] { new("O Hobbit", "2026-03-10"), new("Duna", "2026-05-02"), new("Neuromancer", "2026-07-15"), new("Mistborn: O Império Final", "2026-09-20") }),
        new("S002", "Bruno Carvalho Lima", new[] { "Terror", "Policial" }, new string[] { "Stephen King" }, new SeedCompra[] { new("Drácula", "2026-02-18"), new("O Iluminado", "2026-04-25"), new("Garota Exemplar", "2026-06-30"), new("E Não Sobrou Nenhum", "2026-09-08") }),
        new("S003", "Carla Mendes", new[] { "Romance", "Clássicos" }, new string[] { "Jane Austen" }, new SeedCompra[] { new("Orgulho e Preconceito", "2026-03-05"), new("Dom Casmurro", "2026-04-12"), new("Jane Eyre", "2026-06-22"), new("O Pequeno Príncipe", "2026-08-30"), new("A Culpa é das Estrelas", "2026-10-02") }),
        new("S004", "Diego Ferreira", new[] { "Autoajuda" }, new string[] {  }, new SeedCompra[] { new("Hábitos Atômicos", "2026-01-20"), new("Mindset", "2026-03-18"), new("O Poder do Hábito", "2026-06-05"), new("Pai Rico, Pai Pobre", "2026-09-14") }),
        new("S005", "Elisa Nogueira", new[] { "Fantasia" }, new string[] { "George R.R. Martin" }, new SeedCompra[] { new("O Leão, a Feiticeira e o Guarda-Roupa", "2026-02-02"), new("O Nome do Vento", "2026-04-20"), new("A Guerra dos Tronos", "2026-08-11") }),
        new("S006", "Fábio Ramos", new[] { "Ficção Científica" }, new string[] { "Isaac Asimov" }, new SeedCompra[] { new("Fundação", "2026-03-03"), new("Eu, Robô", "2026-05-19"), new("1984", "2026-08-02"), new("Admirável Mundo Novo", "2026-10-10") }),
        new("S007", "Gabriela Torres", new[] { "Terror" }, new string[] {  }, new SeedCompra[] { new("It - A Coisa", "2026-02-27"), new("A Assombração da Casa da Colina", "2026-05-30"), new("Frankenstein", "2026-09-01") }),
        new("S008", "Henrique Dias", new[] { "Policial", "Clássicos" }, new string[] { "Agatha Christie", "Arthur Conan Doyle" }, new SeedCompra[] { new("Um Estudo em Vermelho", "2026-01-12"), new("O Cão dos Baskerville", "2026-03-29"), new("Assassinato no Expresso do Oriente", "2026-07-07"), new("O Silêncio dos Inocentes", "2026-10-15") }),
        new("S009", "Isabela Martins", new[] { "Clássicos", "Autoajuda" }, new string[] {  }, new SeedCompra[] { new("A Metamorfose", "2026-04-04"), new("O Velho e o Mar", "2026-06-18"), new("O Homem Mais Rico da Babilônia", "2026-09-25") }),
        new("S010", "João Pedro Alves", new[] { "Fantasia" }, new string[] {  }, new SeedCompra[] {  }),
    };
}
