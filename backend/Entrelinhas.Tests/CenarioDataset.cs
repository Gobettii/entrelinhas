using Entrelinhas.Api.Models;
using Entrelinhas.Api.Services.Chatbot;

namespace Entrelinhas.Tests;

// O catálogo e os clientes do ChatbotSeedDados, em memória, com os mesmos Ids 1 a 46 do entrelinhas_ia
internal static class CenarioDataset
{
    public const string Segredo = "segredo-de-teste";

    public static (List<LivroResumo> Catalogo, List<ClienteTreino> Clientes, Dictionary<int, int> Vendidos) Criar()
    {
        var catalogo = ChatbotSeedDados.Livros
            .Select((s, i) => new LivroResumo(i + 1, s.Titulo, s.Autor, s.Categoria, s.Paginas, s.Sinopse, s.Ativo && s.Estoque > 0))
            .ToList();
        var porTitulo = catalogo.ToDictionary(l => l.Titulo);
        var clientes = ChatbotSeedDados.Clientes.Select(c => new ClienteTreino(
            c.Codigo,
            c.Categorias.Select(x => new PreferenciaCliente { Tipo = TipoPreferencia.Categoria, Valor = x, Origem = OrigemPreferencia.Perfil })
                .Concat(c.Autores.Select(x => new PreferenciaCliente { Tipo = TipoPreferencia.Autor, Valor = x, Origem = OrigemPreferencia.Perfil }))
                .ToList(),
            c.Compras.Select(x => new CompraHistorico(porTitulo[x.Titulo],
                DateTime.SpecifyKind(DateTime.ParseExact(x.Data, "yyyy-MM-dd", null).AddHours(15), DateTimeKind.Utc))).ToList()
        )).ToList();
        var vendidos = clientes.SelectMany(c => c.Compras).GroupBy(c => c.Livro.Id).ToDictionary(g => g.Key, g => g.Count());
        return (catalogo, clientes, vendidos);
    }

    public static OpcoesDataset Opcoes(int semente = 42, int repeticoes = 2) => new()
    {
        Semente = semente,
        Repeticoes = repeticoes,
        ClientesForaDoTreino = ChatbotSeedDados.ClientesDaApresentacao.ToHashSet()
    };

    public static string PastaTemporaria(string nome) =>
        Path.Combine(Path.GetTempPath(), $"entrelinhas-{nome}-{Guid.NewGuid()}");
}
