# Tarefa: Passo 5 do chatbot (RNF0044): massa de dados de desenvolvimento (seed)

Continuação dos Passos 1 a 4 (já aplicados). Aplique **só** o que está descrito. Não faça commit. Responda em português (BR).

## O que este passo entrega
Um catálogo de 46 livros em 7 categorias (com um livro esgotado e um inativo, para testar disponibilidade) e 10 clientes **fictícios** com preferências e históricos de compra. Dois deles (S001 e S002) são os clientes da apresentação, com gostos e históricos bem diferentes. Um (S010) é cliente novo, sem compras. Esses dados servem para treinar e demonstrar o chatbot.

## Regras
- Mesmas pastas e namespaces dos passos anteriores.
- **Não execute o seed neste passo.** Quem decide rodar sou eu. No final, apenas me diga o comando exato.
- `ChatbotSeeder.CriarCliente` foi escrito com base no que se sabe da tabela `Clientes`. **Leia `Cliente.cs`** e ajuste só esse método (nomes e tipos das propriedades, campos obrigatórios, telefone, gênero, data de nascimento), mantendo: dados fictícios, `SenhaHash = "SEED-SEM-LOGIN"` (cliente do seed não faz login), CPF fictício com dígitos válidos e e-mail terminado em `@seed.entrelinhas.test`. Se algum campo obrigatório não tiver valor óbvio, use um valor fictício neutro e me avise.
- Faça o mesmo com `Livro` se algum campo obrigatório faltar (o seed preenche editora, edição, ISBN, dimensões, grupo de precificação 1 etc.).
- Se algo não compilar, corrija só o necessário nos arquivos novos e me diga o que mudou. Se o problema estiver em código existente, pare e me avise.
- Se algum teste falhar, **não altere a lógica sem me avisar**: mostre o nome do teste, a mensagem e diga se o erro está no teste ou no código.

## Passo A: arquivos novos na API

### `Services/Chatbot/ChatbotSeedDados.cs`
```csharp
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
```

### `Services/Chatbot/ChatbotSeeder.cs`
```csharp
using System.Globalization;
using Entrelinhas.Api.Data;
using Entrelinhas.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Entrelinhas.Api.Services.Chatbot;

public sealed record SeedResultado(int LivrosCriados, int ClientesCriados, int PedidosCriados);

// Popula o banco de DESENVOLVIMENTO com o catálogo e os clientes de ChatbotSeedDados.
// Pode ser executado várias vezes: não duplica livros (título + autor) nem clientes (código).
public class ChatbotSeeder
{
    private readonly ApplicationDbContext _db;

    public ChatbotSeeder(ApplicationDbContext db) => _db = db;

    public async Task<SeedResultado> ExecutarAsync(CancellationToken ct = default)
    {
        _db.UsuarioResponsavel = "seed-chatbot"; // RNF0012

        // ---- Livros ----
        var existentes = await _db.Livros.ToListAsync(ct);
        var porChave = existentes
            .GroupBy(l => Chave(l.Titulo, l.Autor))
            .ToDictionary(g => g.Key, g => g.First());
        var codigosUsados = existentes.Select(l => l.Codigo).ToHashSet();

        var livrosCriados = 0;
        var numero = 0;
        foreach (var s in ChatbotSeedDados.Livros)
        {
            numero++;
            if (porChave.ContainsKey(Chave(s.Titulo, s.Autor))) continue;

            var codigo = $"SEED-{numero:000}";
            while (!codigosUsados.Add(codigo)) codigo += "X";

            var preco = Math.Round(19.9m + s.Paginas * 0.06m, 2);
            var livro = new Livro
            {
                Codigo = codigo,
                Autor = s.Autor,
                Categoria = s.Categoria,
                Ano = s.Ano,
                Titulo = s.Titulo,
                Editora = "Editora Exemplo",
                Edicao = "1ª edição",
                Isbn = IsbnFicticio(numero),
                NumeroPaginas = s.Paginas,
                Sinopse = s.Sinopse,
                Altura = 21m,
                Largura = 14m,
                Peso = 0.4m,
                Profundidade = 3m,
                GrupoPrecificacaoId = 1,
                CodigoBarras = IsbnFicticio(numero),
                Ativo = s.Ativo,
                QuantidadeEstoque = s.Estoque,
                ValorCustoMaximo = Math.Round(preco * 0.6m, 2),
                PrecoVenda = preco
            };
            _db.Livros.Add(livro);
            porChave[Chave(s.Titulo, s.Autor)] = livro;
            livrosCriados++;
        }
        await _db.SaveChangesAsync(ct);

        var porTitulo = ChatbotSeedDados.Livros.ToDictionary(
            s => s.Titulo,
            s => porChave[Chave(s.Titulo, s.Autor)]);

        // ---- Clientes, preferências e compras ----
        var clientesCriados = 0;
        var pedidosCriados = 0;
        var indice = 0;
        foreach (var s in ChatbotSeedDados.Clientes)
        {
            indice++;
            if (await _db.Clientes.AnyAsync(c => c.Codigo == s.Codigo, ct)) continue;

            var cliente = CriarCliente(s, indice);
            _db.Clientes.Add(cliente);
            await _db.SaveChangesAsync(ct); // precisa do Id para as preferências e os pedidos
            clientesCriados++;

            foreach (var categoria in s.Categorias)
                _db.PreferenciasCliente.Add(NovaPreferencia(cliente.Id, TipoPreferencia.Categoria, categoria));
            foreach (var autor in s.Autores)
                _db.PreferenciasCliente.Add(NovaPreferencia(cliente.Id, TipoPreferencia.Autor, autor));

            foreach (var compra in s.Compras)
            {
                var livro = porTitulo[compra.Titulo];
                var data = DateTime.SpecifyKind(
                    DateTime.ParseExact(compra.Data, "yyyy-MM-dd", CultureInfo.InvariantCulture).AddHours(15),
                    DateTimeKind.Utc);

                var pedido = new Pedido
                {
                    ClienteId = cliente.Id,
                    DataCriacao = data,
                    Status = StatusPedido.Entregue,
                    Subtotal = livro.PrecoVenda,
                    Frete = 0m,
                    Total = livro.PrecoVenda
                };
                pedido.Itens.Add(new ItemPedido { LivroId = livro.Id, Quantidade = 1, PrecoUnitario = livro.PrecoVenda });
                pedido.Historico.Add(new HistoricoStatusPedido
                {
                    Status = StatusPedido.Entregue,
                    DataHora = data,
                    Observacao = "Dados de desenvolvimento (seed do chatbot)"
                });
                _db.Pedidos.Add(pedido);
                pedidosCriados++;
            }
            await _db.SaveChangesAsync(ct);
        }

        return new SeedResultado(livrosCriados, clientesCriados, pedidosCriados);
    }

    private static PreferenciaCliente NovaPreferencia(int clienteId, TipoPreferencia tipo, string valor) => new()
    {
        ClienteId = clienteId,
        Tipo = tipo,
        Valor = valor,
        Origem = OrigemPreferencia.Perfil,
        DataCriacao = DateTime.UtcNow
    };

    // ADAPTAR: os campos abaixo seguem o que se sabe da tabela Clientes
    // (Codigo, Nome, Genero, DataNascimento, Cpf, Email, SenhaHash, telefone, Ativo, Ranking).
    // Ajuste nomes e tipos conforme Cliente.cs. Os dados são fictícios: o cliente do seed não faz login.
    private static Cliente CriarCliente(SeedCliente s, int indice) => new()
    {
        Codigo = s.Codigo,
        Nome = s.Nome,
        Cpf = CpfFicticio(indice),
        Email = $"{s.Codigo.ToLowerInvariant()}@seed.entrelinhas.test",
        SenhaHash = "SEED-SEM-LOGIN",
        Ativo = true
    };

    private static string Chave(string titulo, string autor) =>
        TextoNormalizador.Normalizar(titulo) + "|" + TextoNormalizador.Normalizar(autor);

    // CPF com dígitos verificadores corretos, derivado do índice (nunca é de uma pessoa real conhecida)
    private static string CpfFicticio(int indice)
    {
        var d = new int[11];
        var baseNumero = (900000000 + indice * 7919).ToString("000000000", CultureInfo.InvariantCulture);
        for (var i = 0; i < 9; i++) d[i] = baseNumero[i] - '0';
        d[9] = DigitoCpf(d, 9, 10);
        d[10] = DigitoCpf(d, 10, 11);
        return string.Concat(d);
    }

    private static int DigitoCpf(int[] d, int quantidade, int pesoInicial)
    {
        var soma = 0;
        for (var i = 0; i < quantidade; i++) soma += d[i] * (pesoInicial - i);
        var resto = soma % 11;
        return resto < 2 ? 0 : 11 - resto;
    }

    // ISBN-13 sintético com dígito verificador válido
    private static string IsbnFicticio(int numero)
    {
        var corpo = "978000" + numero.ToString("000000", CultureInfo.InvariantCulture); // 12 dígitos
        var soma = 0;
        for (var i = 0; i < 12; i++) soma += (corpo[i] - '0') * (i % 2 == 0 ? 1 : 3);
        return corpo + ((10 - soma % 10) % 10);
    }
}
```

## Passo B: `Program.cs`
Registre o seeder junto dos outros serviços:

```csharp
builder.Services.AddScoped<ChatbotSeeder>();
```

Depois de `var app = builder.Build();` (e de qualquer migração automática que já exista), **antes** de `app.Run()`, acrescente este bloco, que só executa quando a API é iniciada com o argumento `--seed-chatbot`, e só em Development:

```csharp
if (args.Contains("--seed-chatbot"))
{
    if (!app.Environment.IsDevelopment())
    {
        Console.WriteLine("O seed do chatbot só roda no ambiente Development.");
        return;
    }

    using var escopo = app.Services.CreateScope();
    var resultado = await escopo.ServiceProvider.GetRequiredService<ChatbotSeeder>().ExecutarAsync();
    Console.WriteLine($"Seed do chatbot: {resultado.LivrosCriados} livros, {resultado.ClientesCriados} clientes e {resultado.PedidosCriados} pedidos criados.");
    return;
}
```
(Se o `Program.cs` não usar instruções de nível superior, adapte o `return` para o estilo do arquivo e me avise.)

## Passo C: testes
Crie `ChatbotSeedTests.cs` no projeto de testes:

```csharp
using Entrelinhas.Api.Data;
using Entrelinhas.Api.Models;
using Entrelinhas.Api.Services.Chatbot;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Entrelinhas.Tests;

public class ChatbotSeedTests
{
    private static ApplicationDbContext NovoBanco() =>
        new(new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    // ---------- Consistência dos dados ----------

    [Fact]
    public void Livros_TemTituloUnicoESinopseDentroDoLimiteDoPrompt()
    {
        var titulos = ChatbotSeedDados.Livros.Select(l => l.Titulo).ToList();
        Assert.Equal(titulos.Count, titulos.Distinct().Count());
        Assert.All(ChatbotSeedDados.Livros, l => Assert.True(l.Sinopse.Length <= PromptBuilder.MaximoSinopse, l.Titulo));
    }

    [Fact]
    public void Catalogo_TemPeloMenosSeteCategoriasComVariosLivrosCada()
    {
        var porCategoria = ChatbotSeedDados.Livros.GroupBy(l => l.Categoria).ToList();
        Assert.True(porCategoria.Count >= 7);
        Assert.All(porCategoria, g => Assert.True(g.Count() >= 5, g.Key));
    }

    [Fact]
    public void Catalogo_TemLivroEsgotadoEInativoParaTestarDisponibilidade()
    {
        Assert.Contains(ChatbotSeedDados.Livros, l => l.Ativo && l.Estoque == 0);
        Assert.Contains(ChatbotSeedDados.Livros, l => !l.Ativo);
    }

    [Fact]
    public void Clientes_TemCodigosUnicosEComprasDeLivrosQueExistem()
    {
        var codigos = ChatbotSeedDados.Clientes.Select(c => c.Codigo).ToList();
        Assert.Equal(codigos.Count, codigos.Distinct().Count());

        var titulos = ChatbotSeedDados.Livros.Select(l => l.Titulo).ToHashSet();
        foreach (var cliente in ChatbotSeedDados.Clientes)
        {
            Assert.All(cliente.Compras, c => Assert.Contains(c.Titulo, titulos));
            Assert.All(cliente.Compras, c => Assert.True(DateOnly.TryParseExact(c.Data, "yyyy-MM-dd", out _), c.Data));
        }
    }

    [Fact]
    public void Clientes_PreferenciasUsamCategoriasEAutoresDoCatalogo()
    {
        var categorias = ChatbotSeedDados.Livros.Select(l => l.Categoria).ToHashSet();
        var autores = ChatbotSeedDados.Livros.Select(l => l.Autor).ToHashSet();
        foreach (var cliente in ChatbotSeedDados.Clientes)
        {
            Assert.All(cliente.Categorias, c => Assert.Contains(c, categorias));
            Assert.All(cliente.Autores, a => Assert.Contains(a, autores));
        }
    }

    [Fact]
    public void ClientesDaApresentacao_TemGostosEHistoricosDistintos()
    {
        var ana = ChatbotSeedDados.Clientes.Single(c => c.Codigo == "S001");
        var bruno = ChatbotSeedDados.Clientes.Single(c => c.Codigo == "S002");

        Assert.Empty(ana.Categorias.Intersect(bruno.Categorias));
        Assert.Empty(ana.Compras.Select(c => c.Titulo).Intersect(bruno.Compras.Select(c => c.Titulo)));
        Assert.True(ana.Compras.Length >= 3 && bruno.Compras.Length >= 3);
        Assert.Equal(new[] { "S001", "S002" }, ChatbotSeedDados.ClientesDaApresentacao);
    }

    [Fact]
    public void Clientes_IncluemUmClienteNovoSemCompras()
    {
        Assert.Contains(ChatbotSeedDados.Clientes, c => c.Compras.Length == 0 && c.Categorias.Length > 0);
    }

    // ---------- Seeder ----------

    [Fact]
    public async Task Seeder_CriaOCatalogoOsClientesAsPreferenciasEOsPedidos()
    {
        var db = NovoBanco();

        var r = await new ChatbotSeeder(db).ExecutarAsync();

        Assert.Equal(ChatbotSeedDados.Livros.Count, r.LivrosCriados);
        Assert.Equal(ChatbotSeedDados.Clientes.Count, r.ClientesCriados);
        Assert.Equal(ChatbotSeedDados.Clientes.Sum(c => c.Compras.Length), r.PedidosCriados);
        Assert.Equal(r.PedidosCriados, db.Pedidos.Count(p => p.Status == StatusPedido.Entregue));
        Assert.Equal(
            ChatbotSeedDados.Clientes.Sum(c => c.Categorias.Length + c.Autores.Length),
            db.PreferenciasCliente.Count());
    }

    [Fact]
    public async Task Seeder_PodeSerExecutadoDuasVezesSemDuplicar()
    {
        var db = NovoBanco();
        var seeder = new ChatbotSeeder(db);

        await seeder.ExecutarAsync();
        var segunda = await seeder.ExecutarAsync();

        Assert.Equal(new SeedResultado(0, 0, 0), segunda);
        Assert.Equal(ChatbotSeedDados.Livros.Count, db.Livros.Count());
        Assert.Equal(ChatbotSeedDados.Clientes.Count, db.Clientes.Count());
    }

    [Fact]
    public async Task Seeder_NaoDuplicaLivroQueJaExisteNoCatalogo()
    {
        var db = NovoBanco();
        db.Livros.Add(new Livro { Codigo = "L-ORIGINAL", Titulo = "O Hobbit", Autor = "J.R.R. Tolkien", Categoria = "Fantasia", NumeroPaginas = 310, Ativo = true, QuantidadeEstoque = 5, PrecoVenda = 40m });
        db.SaveChanges();

        var r = await new ChatbotSeeder(db).ExecutarAsync();

        Assert.Equal(ChatbotSeedDados.Livros.Count - 1, r.LivrosCriados);
        Assert.Single(db.Livros.Where(l => l.Titulo == "O Hobbit"));
    }
}
```

## Passo D: verificar
1. `dotnet build Entrelinhas.sln --no-incremental`. Esperado: 0 erros e só os CS8618 antigos dos DTOs como avisos.
2. `dotnet test`. Esperado: **105 testes aprovados** (95 anteriores + 10 novos).
3. **Não rode o seed.** Me diga o comando para eu rodar (deve ser algo como `dotnet run --project <caminho do projeto da API> -- --seed-chatbot`, com o ambiente Development; confirme o comando certo para este projeto, incluindo como definir `ASPNETCORE_ENVIRONMENT` no PowerShell).

## Ao final, me entregue
- Arquivos criados e alterados (caminhos reais), incluindo `Program.cs`.
- Resultado do build e dos testes.
- Ajustes que você fez (principalmente em `CriarCliente`) e por quê.
- O comando exato para rodar o seed.
- Deixe tudo no working tree, sem commit.
