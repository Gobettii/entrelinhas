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

    // Referência ao livro da resposta anterior ("E tem estoque desse livro?"): expressões comparadas como palavras
    // inteiras na pergunta normalizada. "desse tipo de livro" não conta.
    public static readonly IReadOnlyList<string> ExpressoesLivroAnterior = new[]
    {
        "esse livro", "este livro", "desse livro", "deste livro", "nesse livro", "neste livro",
        "esse titulo", "este titulo", "dele", "nele"
    };

    public static bool ReferenciaLivroAnterior(string? pergunta)
    {
        var q = TextoNormalizador.Normalizar(pergunta);
        return ExpressoesLivroAnterior.Any(e => TextoNormalizador.ContemFrase(q, e));
    }

    // Se a pergunta não cita nenhum livro, mas se refere ao "livro anterior", ele entra como citado
    // (o máximo de 3 citados continua valendo). Sem livro anterior, ou sem a expressão, nada muda.
    public static IReadOnlyList<LivroResumo> CitadosComLivroAnterior(
        IReadOnlyList<LivroResumo> citados, string? pergunta, LivroResumo? livroAnterior)
    {
        if (citados.Count > 0 || livroAnterior is null || !ReferenciaLivroAnterior(pergunta)) return citados;
        return new[] { livroAnterior }.Take(MaximoCitados).ToList();
    }

    // Pedido de variação ("me indica outro"): expressões comparadas como palavras inteiras na pergunta normalizada
    public static readonly IReadOnlyList<string> ExpressoesVariacao = new[]
    {
        "outro", "outra", "outros", "outras", "diferente", "diferentes", "mais algum", "mais alguma",
        "mais opcoes", "mais uma opcao", "algo novo"
    };

    public static bool PedidoDeVariacao(string? pergunta)
    {
        var q = TextoNormalizador.Normalizar(pergunta);
        return ExpressoesVariacao.Any(e => TextoNormalizador.ContemFrase(q, e));
    }

    // 4.2 com variação: num pedido de variação, os livros das últimas respostas saem dos recomendáveis (a lista é
    // completada pelos próximos da mesma ordem). Se a exclusão deixaria zero candidatos, ela é ignorada.
    // Os livros citados na pergunta (4.1) não passam por aqui.
    public static IReadOnlyList<LivroResumo> SelecionarRecomendaveisComVariacao(
        IEnumerable<LivroResumo> catalogo,
        IReadOnlySet<int> idsComprados,
        string? pergunta,
        PerfilLeitor perfil,
        IReadOnlyDictionary<int, int> vendidosPorLivro,
        IReadOnlyCollection<int>? livrosRecentes)
    {
        var lista = catalogo as IReadOnlyList<LivroResumo> ?? catalogo.ToList();
        var normal = SelecionarRecomendaveis(lista, idsComprados, pergunta, perfil, vendidosPorLivro);
        if (livrosRecentes is null || livrosRecentes.Count == 0 || !PedidoDeVariacao(pergunta)) return normal;

        var excluidos = idsComprados.Concat(livrosRecentes).ToHashSet();
        var reduzida = SelecionarRecomendaveis(lista, excluidos, pergunta, perfil, vendidosPorLivro);
        return reduzida.Count == 0 ? normal : reduzida;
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
    public static bool CitaTitulo(string q, LivroResumo l)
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
