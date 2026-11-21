# Tarefa: aplicar o Passo 1 do chatbot de recomendação (RNF0044) no Entrelinhas

Você está no repositório do Entrelinhas (API ASP.NET Core .NET 10, EF Core + Npgsql, namespace base `Entrelinhas.Api`). Vou te passar arquivos prontos. Aplique-os no projeto **sem alterar nada além do descrito**. Não faça commit.

## Regras
- Responda em português (BR).
- Antes de criar qualquer arquivo, localize as pastas reais: onde ficam `ApplicationDbContext.cs`, os modelos (`Cliente.cs`, `Livro.cs`, `Pedido.cs`), os serviços existentes (ex.: `AnaliseService`) e o `Program.cs`. Use os **mesmos namespaces e pastas** das classes vizinhas. Se o namespace dos serviços não for `Entrelinhas.Api.Services`, ajuste os arquivos novos.
- Não reescreva arquivos existentes por inteiro: faça só as inserções indicadas.
- Se algo não compilar, corrija **só** o que for necessário nos arquivos novos e me diga o que mudou. Se o problema estiver em código existente, pare e me avise.

## Passo A: modelos
Crie `Models/Chatbot.cs` (junto dos outros modelos) com o conteúdo abaixo, exatamente como está.

```csharp
namespace Entrelinhas.Api.Models;

// RNF0044 (IA): entidades do chatbot de recomendação.
// Contrato: CONTRATO_CHATBOT.md v2.1 (seções 2, 6 e 9).

public enum TipoPreferencia
{
    Categoria,
    Autor
}

// Perfil: o cliente marcou na tela de perfil. Conversa: ele declarou no chat.
public enum OrigemPreferencia
{
    Perfil,
    Conversa
}

public enum PapelMensagem
{
    Cliente,
    Assistente
}

// Categorias e autores que o cliente gosta (alimenta o prompt e o dataset)
public class PreferenciaCliente
{
    public int Id { get; set; }
    public int ClienteId { get; set; }
    public Cliente? Cliente { get; set; }
    public TipoPreferencia Tipo { get; set; }
    public string Valor { get; set; } = string.Empty;
    public OrigemPreferencia Origem { get; set; }
    public DateTime DataCriacao { get; set; }
}

// Uma linha por mensagem. Nas do assistente, guarda tudo o que é preciso para
// auditar a resposta e reaproveitá-la no treino (contexto enviado, saída bruta, validação).
public class MensagemChat
{
    public int Id { get; set; }
    public int ClienteId { get; set; }
    public Cliente? Cliente { get; set; }
    public PapelMensagem Papel { get; set; }

    // Cliente: a pergunta (até 300 caracteres). Assistente: texto final já com títulos preenchidos.
    public string Texto { get; set; } = string.Empty;

    // Somente do assistente
    public string? TipoResposta { get; set; }                   // recomendacao, duvida, ...
    public List<int> LivroIds { get; set; } = new();            // livros recomendados (integer[])
    public string? ContextoJson { get; set; }                   // prompt exato enviado ao modelo
    public string? SaidaBruta { get; set; }                     // JSON como o modelo devolveu
    public int? VersaoModeloId { get; set; }
    public VersaoModelo? VersaoModelo { get; set; }
    public string? ResultadoValidacao { get; set; }             // "ok" ou a regra violada
    public int Tentativas { get; set; }                         // 1 ou 2 (uma nova tentativa)

    public DateTime DataCriacao { get; set; }
}

// Avaliação útil / não útil de uma resposta do assistente (critério d do enunciado)
public class FeedbackResposta
{
    public int Id { get; set; }
    public int MensagemChatId { get; set; }
    public MensagemChat? MensagemChat { get; set; }
    public bool Util { get; set; }
    public DateTime DataCriacao { get; set; }
}

// Cada treinamento gera uma versão. Só uma fica ativa por vez.
public class VersaoModelo
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;            // entrelinhas-rec:v1
    public DateTime DataCriacao { get; set; }
    public string HashDataset { get; set; } = string.Empty;     // SHA-256 do dataset de treino
    public int ExemplosHerdados { get; set; }                   // vindos da versão anterior
    public int ExemplosNovos { get; set; }                      // novas vendas e feedbacks
    public string Metricas { get; set; } = "{}";                // JSON com o resultado da avaliação
    public bool Aprovada { get; set; }
    public bool Ativa { get; set; }
}
```

## Passo B: `ApplicationDbContext.cs`
Faça **duas inserções**, sem mexer no resto (incluindo o `SaveChangesAsync` do RNF0012).

**B1.** Logo depois da linha `public DbSet<LogOperacao> LogsOperacao { get; set; } = null!;` acrescente:

```csharp

    // RNF0044 (IA): chatbot de recomendação
    public DbSet<PreferenciaCliente> PreferenciasCliente { get; set; } = null!;
    public DbSet<MensagemChat> MensagensChat { get; set; } = null!;
    public DbSet<FeedbackResposta> FeedbacksResposta { get; set; } = null!;
    public DbSet<VersaoModelo> VersoesModelo { get; set; } = null!;
```

**B2.** No fim do `OnModelCreating`, logo depois da última linha de configuração (a do `ItemCarrinho` com `ExpiraEm`), acrescente:

```csharp

        // RNF0044 (IA): chatbot de recomendação
        modelBuilder.Entity<PreferenciaCliente>()
            .HasIndex(p => new { p.ClienteId, p.Tipo, p.Valor }).IsUnique();

        modelBuilder.Entity<MensagemChat>()
            .HasIndex(m => new { m.ClienteId, m.DataCriacao });
        modelBuilder.Entity<MensagemChat>()
            .Property(m => m.ContextoJson).HasColumnType("jsonb");
        modelBuilder.Entity<MensagemChat>()
            .HasOne(m => m.VersaoModelo)
            .WithMany()
            .HasForeignKey(m => m.VersaoModeloId);

        // Uma avaliação por resposta (reavaliar altera a existente)
        modelBuilder.Entity<FeedbackResposta>()
            .HasIndex(f => f.MensagemChatId).IsUnique();

        modelBuilder.Entity<VersaoModelo>().HasIndex(v => v.Nome).IsUnique();
        modelBuilder.Entity<VersaoModelo>().Property(v => v.Metricas).HasColumnType("jsonb");
        // O banco garante que só existe uma versão ativa
        modelBuilder.Entity<VersaoModelo>()
            .HasIndex(v => v.Ativa).IsUnique().HasFilter("\"Ativa\" = true");
```

## Passo C: serviços de seleção de candidatos
Crie a pasta `Services/Chatbot/` (ao lado dos outros serviços) com os três arquivos abaixo, exatamente como estão.

### `TextoNormalizador.cs`
```csharp
using System.Globalization;
using System.Text;

namespace Entrelinhas.Api.Services.Chatbot;

// Compara textos sem depender de maiúsculas, acentos ou pontuação.
// "Ficção Científica!" -> "ficcao cientifica"
public static class TextoNormalizador
{
    public static string Normalizar(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return string.Empty;

        var decomposto = texto.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposto.Length);
        foreach (var c in decomposto)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue; // remove o acento
            sb.Append(char.IsLetterOrDigit(c) ? char.ToLowerInvariant(c) : ' ');
        }

        return string.Join(' ', sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    // Procura a frase como palavras inteiras ("anel" não casa com "panela").
    // Os dois textos já devem estar normalizados.
    public static bool ContemFrase(string textoNormalizado, string fraseNormalizada)
    {
        if (fraseNormalizada.Length == 0) return false;
        return (" " + textoNormalizado + " ").Contains(" " + fraseNormalizada + " ");
    }
}
```

### `SelecaoLivros.cs`
```csharp
using Entrelinhas.Api.Models;

namespace Entrelinhas.Api.Services.Chatbot;

// Livro como o chatbot o enxerga (sem preço, estoque exato ou dados pessoais)
public sealed record LivroResumo(
    int Id,
    string Titulo,
    string Autor,
    string Categoria,
    int NumeroPaginas,
    string Sinopse,
    bool Disponivel);   // ativo e com estoque

// Gostos do cliente já normalizados para comparação
public sealed class PerfilLeitor
{
    public HashSet<string> CategoriasPreferidas { get; } = new();
    public HashSet<string> AutoresPreferidos { get; } = new();
    public HashSet<string> CategoriasHistorico { get; } = new();
    public HashSet<string> AutoresHistorico { get; } = new();

    public static PerfilLeitor Criar(IEnumerable<PreferenciaCliente> preferencias, IEnumerable<LivroResumo> livrosComprados)
    {
        var perfil = new PerfilLeitor();
        foreach (var p in preferencias)
        {
            var valor = TextoNormalizador.Normalizar(p.Valor);
            if (p.Tipo == TipoPreferencia.Categoria) perfil.CategoriasPreferidas.Add(valor);
            else perfil.AutoresPreferidos.Add(valor);
        }
        foreach (var l in livrosComprados)
        {
            perfil.CategoriasHistorico.Add(TextoNormalizador.Normalizar(l.Categoria));
            perfil.AutoresHistorico.Add(TextoNormalizador.Normalizar(l.Autor));
        }
        return perfil;
    }
}

// Contrato do chatbot, seção 4. Funções puras: não acessam o banco, por isso são fáceis de testar.
public static class SelecaoLivros
{
    public const int MaximoCandidatos = 8;
    public const int MaximoCitados = 3;

    private static readonly HashSet<string> Artigos = new() { "o", "a", "os", "as", "um", "uma" };

    // 4.1 Livros citados na pergunta: catálogo inteiro, SEM filtros
    // (inclui inativos, sem estoque e já comprados; o campo Disponivel informa a situação).
    public static IReadOnlyList<LivroResumo> BuscarCitados(IEnumerable<LivroResumo> catalogo, string? pergunta)
    {
        var q = TextoNormalizador.Normalizar(pergunta);
        if (q.Length == 0) return Array.Empty<LivroResumo>();

        var lista = catalogo.ToList();
        var porTitulo = lista.Where(l => CitaTitulo(q, l)).OrderBy(l => l.Id);
        var porAutor = lista.Where(l => CitaAutor(q, l)).OrderBy(l => l.Id);

        return porTitulo.Concat(porAutor)
            .DistinctBy(l => l.Id)
            .Take(MaximoCitados)
            .ToList();
    }

    // 4.2 Até 8 livros recomendáveis: ativo, com estoque e ainda não comprado.
    // Prioridade: 0 citado na pergunta, 1 preferências, 2 histórico, 3 complemento (mais vendidos).
    // As palavras da pergunta só PRIORIZAM: nunca eliminam candidatos do perfil.
    public static IReadOnlyList<LivroResumo> SelecionarRecomendaveis(
        IEnumerable<LivroResumo> catalogo,
        IReadOnlySet<int> idsComprados,
        string? pergunta,
        PerfilLeitor perfil,
        IReadOnlyDictionary<int, int> vendidosPorLivro)
    {
        var q = TextoNormalizador.Normalizar(pergunta);

        return catalogo
            .Where(l => l.Disponivel && !idsComprados.Contains(l.Id))
            .Select(l => (Livro: l, Nivel: Nivel(l, q, perfil)))
            .OrderBy(x => x.Nivel)
            .ThenByDescending(x => vendidosPorLivro.TryGetValue(x.Livro.Id, out var v) ? v : 0)
            .ThenBy(x => x.Livro.Id)
            .Take(MaximoCandidatos)
            .Select(x => x.Livro)
            .ToList();
    }

    private static int Nivel(LivroResumo l, string perguntaNormalizada, PerfilLeitor perfil)
    {
        var categoria = TextoNormalizador.Normalizar(l.Categoria);
        var autor = TextoNormalizador.Normalizar(l.Autor);

        if (CitaTitulo(perguntaNormalizada, l) || CitaAutor(perguntaNormalizada, l) ||
            TextoNormalizador.ContemFrase(perguntaNormalizada, categoria)) return 0;
        if (perfil.CategoriasPreferidas.Contains(categoria) || perfil.AutoresPreferidos.Contains(autor)) return 1;
        if (perfil.CategoriasHistorico.Contains(categoria) || perfil.AutoresHistorico.Contains(autor)) return 2;
        return 3;
    }

    // Título completo ou sem o artigo inicial ("o hobbit" ou "hobbit").
    // Títulos com menos de 3 letras (ex.: "It") não são reconhecidos, para evitar falsos positivos.
    private static bool CitaTitulo(string q, LivroResumo l)
    {
        var titulo = TextoNormalizador.Normalizar(l.Titulo);
        if (titulo.Length >= 3 && TextoNormalizador.ContemFrase(q, titulo)) return true;

        var partes = titulo.Split(' ');
        if (partes.Length > 1 && Artigos.Contains(partes[0]))
        {
            var semArtigo = string.Join(' ', partes.Skip(1));
            return semArtigo.Length >= 3 && TextoNormalizador.ContemFrase(q, semArtigo);
        }
        return false;
    }

    // Nome completo do autor ou só o sobrenome (último nome, com 4+ letras)
    private static bool CitaAutor(string q, LivroResumo l)
    {
        var autor = TextoNormalizador.Normalizar(l.Autor);
        if (autor.Length == 0) return false;
        if (TextoNormalizador.ContemFrase(q, autor)) return true;

        var sobrenome = autor.Split(' ').Last();
        return sobrenome.Length >= 4 && TextoNormalizador.ContemFrase(q, sobrenome);
    }
}
```

### `CandidatosService.cs`
```csharp
using Entrelinhas.Api.Data;
using Entrelinhas.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Entrelinhas.Api.Services.Chatbot;

public sealed record CompraHistorico(LivroResumo Livro, DateTime DataCompra);

// Tudo o que o PromptBuilder precisa para montar o contexto do modelo
public sealed record ResultadoSelecao(
    IReadOnlyList<LivroResumo> Candidatos,
    IReadOnlyList<LivroResumo> Citados,
    IReadOnlyList<CompraHistorico> Historico,
    IReadOnlyList<PreferenciaCliente> Preferencias);

// Lê o banco e delega a escolha às funções puras de SelecaoLivros.
public class CandidatosService
{
    private readonly ApplicationDbContext _db;

    public CandidatosService(ApplicationDbContext db) => _db = db;

    public async Task<ResultadoSelecao> SelecionarAsync(int clienteId, string pergunta, CancellationToken ct = default)
    {
        // Pedidos que contam como compra: aprovados em diante (reprovados e em processamento não)
        var statusCompra = new[]
        {
            StatusPedido.Aprovada, StatusPedido.EmTransporte, StatusPedido.Entregue,
            StatusPedido.EmTroca, StatusPedido.TrocaAutorizada
        };

        var catalogo = await _db.Livros.AsNoTracking()
            .Select(l => new LivroResumo(l.Id, l.Titulo, l.Autor, l.Categoria, l.NumeroPaginas, l.Sinopse,
                l.Ativo && l.QuantidadeEstoque > 0))
            .ToListAsync(ct);

        var compras = await _db.Pedidos.AsNoTracking()
            .Where(p => p.ClienteId == clienteId && statusCompra.Contains(p.Status))
            .SelectMany(p => p.Itens.Select(i => new { i.LivroId, p.DataCriacao }))
            .ToListAsync(ct);

        var vendidos = await _db.Pedidos.AsNoTracking()
            .Where(p => statusCompra.Contains(p.Status))
            .SelectMany(p => p.Itens)
            .GroupBy(i => i.LivroId)
            .Select(g => new { LivroId = g.Key, Total = g.Sum(i => i.Quantidade) })
            .ToDictionaryAsync(x => x.LivroId, x => x.Total, ct);

        var preferencias = await _db.PreferenciasCliente.AsNoTracking()
            .Where(p => p.ClienteId == clienteId)
            .ToListAsync(ct);

        var porId = catalogo.ToDictionary(l => l.Id);

        // Um livro comprado mais de uma vez aparece uma só vez, com a data da compra mais recente
        var historico = compras
            .Where(c => porId.ContainsKey(c.LivroId))
            .GroupBy(c => c.LivroId)
            .Select(g => new CompraHistorico(porId[g.Key], g.Max(c => c.DataCriacao)))
            .OrderByDescending(h => h.DataCompra)
            .ToList();

        var idsComprados = historico.Select(h => h.Livro.Id).ToHashSet();
        var perfil = PerfilLeitor.Criar(preferencias, historico.Select(h => h.Livro));

        return new ResultadoSelecao(
            SelecaoLivros.SelecionarRecomendaveis(catalogo, idsComprados, pergunta, perfil, vendidos),
            SelecaoLivros.BuscarCitados(catalogo, pergunta),
            historico,
            preferencias);
    }
}
```

No `Program.cs`, registre o serviço junto dos outros `AddScoped` existentes, seguindo o mesmo estilo:

```csharp
builder.Services.AddScoped<CandidatosService>();
```
(acrescente o `using Entrelinhas.Api.Services.Chatbot;` se for necessário)

## Passo D: testes xUnit
1. Verifique se já existe um projeto de testes na solução. Se **não** existir, crie: `dotnet new xunit -n Entrelinhas.Tests`, adicione-o à solução (`dotnet sln add`) e referencie o projeto da API (`dotnet add Entrelinhas.Tests reference <projeto da API>`).
2. Crie `SelecaoLivrosTests.cs` no projeto de testes com o conteúdo abaixo, exatamente como está.

```csharp
using Entrelinhas.Api.Models;
using Entrelinhas.Api.Services.Chatbot;
using Xunit;

namespace Entrelinhas.Tests;

public class SelecaoLivrosTests
{
    private static LivroResumo L(int id, string titulo, string autor, string categoria, bool disponivel = true) =>
        new(id, titulo, autor, categoria, 300, "Sinopse", disponivel);

    private static readonly List<LivroResumo> Catalogo = new()
    {
        L(1, "O Hobbit", "J.R.R. Tolkien", "Fantasia"),
        L(2, "A Sociedade do Anel", "J.R.R. Tolkien", "Fantasia"),
        L(3, "It", "Stephen King", "Terror"),
        L(4, "O Iluminado", "Stephen King", "Terror"),
        L(5, "Drácula", "Bram Stoker", "Terror"),
        L(6, "Neuromancer", "William Gibson", "Ficção Científica"),
        L(7, "Duna", "Frank Herbert", "Ficção Científica"),
        L(8, "Dom Casmurro", "Machado de Assis", "Romance"),
    };

    private static readonly IReadOnlySet<int> NenhumComprado = new HashSet<int>();
    private static readonly IReadOnlyDictionary<int, int> NenhumaVenda = new Dictionary<int, int>();
    private static PerfilLeitor PerfilVazio() => PerfilLeitor.Criar(Array.Empty<PreferenciaCliente>(), Array.Empty<LivroResumo>());

    private static PerfilLeitor PerfilComPreferencia(TipoPreferencia tipo, string valor) =>
        PerfilLeitor.Criar(new[] { new PreferenciaCliente { Tipo = tipo, Valor = valor } }, Array.Empty<LivroResumo>());

    // ---------- Normalização ----------

    [Fact]
    public void Normalizar_RemoveAcentoPontuacaoEMaiuscula()
    {
        Assert.Equal("ficcao cientifica", TextoNormalizador.Normalizar("  Ficção Científica! "));
    }

    [Fact]
    public void ContemFrase_ExigePalavraInteira()
    {
        Assert.False(TextoNormalizador.ContemFrase("quero uma panela", "anel"));
        Assert.True(TextoNormalizador.ContemFrase("quero o anel", "anel"));
    }

    // ---------- 4.1 Livros citados ----------

    [Fact]
    public void BuscarCitados_AchaPeloTituloSemAcentoEMaiuscula()
    {
        var r = SelecaoLivros.BuscarCitados(Catalogo, "QUANTAS PÁGINAS TEM NEUROMANCER?");
        Assert.Equal(new[] { 6 }, r.Select(l => l.Id));
    }

    [Fact]
    public void BuscarCitados_AchaSemOArtigoInicial()
    {
        var r = SelecaoLivros.BuscarCitados(Catalogo, "vocês têm hobbit?");
        Assert.Equal(new[] { 1 }, r.Select(l => l.Id));
    }

    [Fact]
    public void BuscarCitados_LivroInexistenteNaoDevolveNada()
    {
        Assert.Empty(SelecaoLivros.BuscarCitados(Catalogo, "Vocês têm Harry Potter?"));
    }

    [Fact]
    public void BuscarCitados_IncluiLivroIndisponivelInformandoIsso()
    {
        var catalogo = new List<LivroResumo> { L(7, "Duna", "Frank Herbert", "Ficção Científica", disponivel: false) };
        var r = SelecaoLivros.BuscarCitados(catalogo, "tem Duna?");
        Assert.Single(r);
        Assert.False(r[0].Disponivel);
    }

    [Fact]
    public void BuscarCitados_AchaPeloSobrenomeDoAutor()
    {
        var r = SelecaoLivros.BuscarCitados(Catalogo, "o que vocês têm do Tolkien?");
        Assert.Equal(new[] { 1, 2 }, r.Select(l => l.Id));
    }

    [Fact]
    public void BuscarCitados_DevolveNoMaximoTres()
    {
        var r = SelecaoLivros.BuscarCitados(Catalogo, "tolkien e king");
        Assert.Equal(3, r.Count);
    }

    // ---------- 4.2 Recomendáveis ----------

    [Fact]
    public void Recomendaveis_ExcluiInativoSemEstoqueEJaComprado()
    {
        var catalogo = new List<LivroResumo>
        {
            L(1, "O Hobbit", "Tolkien", "Fantasia"),
            L(2, "Livro Sem Estoque", "Autor", "Fantasia", disponivel: false),
            L(3, "Livro Comprado", "Autor", "Fantasia"),
        };
        var comprados = new HashSet<int> { 3 };

        var r = SelecaoLivros.SelecionarRecomendaveis(catalogo, comprados, "me indica algo", PerfilVazio(), NenhumaVenda);

        Assert.Equal(new[] { 1 }, r.Select(l => l.Id));
    }

    [Fact]
    public void Recomendaveis_CategoriaCitadaNaPerguntaVemPrimeiro()
    {
        var perfil = PerfilComPreferencia(TipoPreferencia.Categoria, "Fantasia");

        var r = SelecaoLivros.SelecionarRecomendaveis(Catalogo, NenhumComprado, "quero algo de terror", perfil, NenhumaVenda);

        Assert.Equal(new[] { 3, 4, 5 }, r.Take(3).Select(l => l.Id));   // terror (pergunta)
        Assert.Equal(new[] { 1, 2 }, r.Skip(3).Take(2).Select(l => l.Id)); // fantasia (preferência)
    }

    [Fact]
    public void Recomendaveis_PerguntaSemPalavraReconhecivelUsaOPerfil()
    {
        var perfil = PerfilComPreferencia(TipoPreferencia.Categoria, "Fantasia");

        var r = SelecaoLivros.SelecionarRecomendaveis(Catalogo, NenhumComprado, "me indica um livro", perfil, NenhumaVenda);

        Assert.Equal(new[] { 1, 2 }, r.Take(2).Select(l => l.Id));
    }

    [Fact]
    public void Recomendaveis_HistoricoPesaMaisQueOComplemento()
    {
        var comprado = L(6, "Neuromancer", "William Gibson", "Ficção Científica");
        var perfil = PerfilLeitor.Criar(Array.Empty<PreferenciaCliente>(), new[] { comprado });
        var comprados = new HashSet<int> { 6 };

        var r = SelecaoLivros.SelecionarRecomendaveis(Catalogo, comprados, "me indica algo", perfil, NenhumaVenda);

        Assert.Equal(7, r[0].Id); // Duna: mesma categoria do livro comprado
    }

    [Fact]
    public void Recomendaveis_CriterioDaPerguntaNaoEliminaOutrosCandidatos()
    {
        // "menos de 200 páginas" não filtra: o backend valida os critérios depois, na resposta do modelo
        var r = SelecaoLivros.SelecionarRecomendaveis(
            Catalogo, NenhumComprado, "quero terror com menos de 200 páginas", PerfilVazio(), NenhumaVenda);

        Assert.Equal(8, r.Count);
        Assert.Equal(new[] { 3, 4, 5 }, r.Take(3).Select(l => l.Id));
    }

    [Fact]
    public void Recomendaveis_MaisVendidosDesempatam()
    {
        var vendidos = new Dictionary<int, int> { [8] = 50, [7] = 10 };

        var r = SelecaoLivros.SelecionarRecomendaveis(Catalogo, NenhumComprado, "me indica algo", PerfilVazio(), vendidos);

        Assert.Equal(new[] { 8, 7 }, r.Take(2).Select(l => l.Id));
    }

    [Fact]
    public void Recomendaveis_NuncaPassaDeOitoNemRepete()
    {
        var catalogo = Enumerable.Range(1, 20).Select(i => L(i, $"Livro {i}", "Autor", "Romance")).ToList();

        var r = SelecaoLivros.SelecionarRecomendaveis(catalogo, NenhumComprado, "me indica algo", PerfilVazio(), NenhumaVenda);

        Assert.Equal(8, r.Count);
        Assert.Equal(r.Count, r.Select(l => l.Id).Distinct().Count());
    }

    [Fact]
    public void Recomendaveis_SemNenhumDisponivelDevolveListaVazia()
    {
        var catalogo = new List<LivroResumo> { L(1, "Esgotado", "Autor", "Romance", disponivel: false) };

        var r = SelecaoLivros.SelecionarRecomendaveis(catalogo, NenhumComprado, "me indica algo", PerfilVazio(), NenhumaVenda);

        Assert.Empty(r);
    }
}
```

## Passo E: verificar
1. `dotnet build` na solução. Corrija apenas o necessário (ver Regras).
2. `dotnet test`. Esperado: **15 testes passando**. Se algum falhar, mostre o nome do teste e a mensagem, explique se o erro está no teste ou na lógica, e **não altere a lógica sem me avisar**.

## Passo F: migration
1. Rode `dotnet ef migrations add AdicionarChatbot` no projeto da API.
2. Abra a migration gerada e **confira o `Up()`**. Ele deve criar somente: `PreferenciasCliente`, `VersoesModelo`, `MensagensChat`, `FeedbacksResposta` e seus índices. Se houver qualquer `AlterTable`, `DropColumn`, `DropTable` ou alteração em tabela já existente, **pare** e me mostre antes de continuar.
3. Mostre um resumo do que a migration cria (tabelas, colunas principais, índices, em especial o índice único parcial `Ativa = true` em `VersoesModelo`).
4. **Peça minha confirmação** antes de rodar `dotnet ef database update`. Depois de confirmado, aplique e verifique que as 4 tabelas existem.

## Ao final, me entregue
- Lista dos arquivos criados e alterados (com os caminhos reais).
- Resultado do `dotnet build` e do `dotnet test`.
- Nome do arquivo da migration.
- Qualquer ajuste que você tenha precisado fazer, e por quê.
- Não faça commit; deixe as alterações no working tree para eu revisar com `git diff`.
