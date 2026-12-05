using Entrelinhas.Api.Data;
using Entrelinhas.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Entrelinhas.Api.Services.Chatbot;

// Lê o banco, monta os clientes e chama o gerador (puro) e o exportador.
public class DatasetService
{
    private static readonly StatusPedido[] StatusCompra =
    {
        StatusPedido.Aprovada, StatusPedido.EmTransporte, StatusPedido.Entregue,
        StatusPedido.EmTroca, StatusPedido.TrocaAutorizada
    };

    private readonly ApplicationDbContext _db;
    private readonly IConfiguration _config;

    public DatasetService(ApplicationDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    private string Segredo => _config["Dataset:Segredo"] ?? "segredo-de-desenvolvimento";

    // Dataset v1 (sem versão anterior)
    public async Task<ManifestoDataset> GerarAsync(
        string pasta, string prefixoClientes = "S", int semente = 42, int repeticoes = 2, CancellationToken ct = default)
    {
        DatasetExportador.GarantirPastaDeSaidaVazia(pasta);
        var (catalogo, clientes, vendidos) = await CarregarAsync(prefixoClientes, vendidosAte: null, ct);

        var opcoes = Opcoes(semente, repeticoes);
        var resultado = GeradorDataset.Gerar(catalogo, clientes, vendidos, opcoes);
        return await DatasetExportador.ExportarAsync(resultado, clientes, pasta, opcoes, Segredo, DateTime.UtcNow, ct);
    }

    // Dataset v2 cumulativo (contrato, seções 8 e 9). A popularidade (vendidos) é congelada na data do dataset
    // anterior: assim os pontos antigos se regeneram idênticos e só entram como novos os pontos que de fato mudaram.
    // arquivoExcluirPerguntas (opcional): CSV de avaliação manual; feedback com essas perguntas não entra
    public async Task<ManifestoDatasetV2> GerarV2Async(
        string pasta, string pastaAnterior, string arquivoFeedback, string? arquivoExcluirPerguntas = null,
        string prefixoClientes = "S", CancellationToken ct = default)
    {
        DatasetV2.GarantirPastaDiferenteDaAnterior(pasta, pastaAnterior);
        DatasetExportador.GarantirPastaDeSaidaVazia(pasta);

        var anterior = DatasetV2.LerAnterior(pastaAnterior);
        var feedback = DatasetV2.LerFeedback(arquivoFeedback);
        var reservadas = arquivoExcluirPerguntas is null ? null : AvaliacaoManual.PerguntasNormalizadas(arquivoExcluirPerguntas);
        var (catalogo, clientes, vendidos) = await CarregarAsync(prefixoClientes, anterior.GeradoEmUtc, ct);

        var opcoes = Opcoes(anterior.Semente, anterior.Repeticoes);
        var regenerados = GeradorDataset.Gerar(catalogo, clientes, vendidos, opcoes);
        var generos = GeradorDataset.GerarGenerosInexistentes(catalogo, clientes, vendidos, opcoes);
        var paginas = GeradorDataset.GerarPaginasDificeisComDescartes(catalogo, clientes, vendidos, opcoes);
        var exploracao = GeradorDataset.GerarExploracaoCatalogo(catalogo, clientes, vendidos, opcoes);
        var criterios = GeradorDataset.GerarCriteriosNaoSuportados(catalogo, clientes, vendidos, opcoes);

        var compras = clientes.SelectMany(c => c.Compras).ToList();
        var resultado = DatasetV2.Combinar(
            anterior, opcoes, regenerados, generos, feedback, Segredo,
            compras.Count, compras.Count(c => c.DataCompra > anterior.GeradoEmUtc), DateTime.UtcNow, paginas.Exemplos, reservadas, paginas.SemResultadosFalso, exploracao, criterios);

        return await DatasetV2.GravarAsync(pasta, anterior, resultado, ct);
    }

    private static OpcoesDataset Opcoes(int semente, int repeticoes) => new()
    {
        Semente = semente,
        Repeticoes = repeticoes,
        ClientesForaDoTreino = ChatbotSeedDados.ClientesDaApresentacao.ToHashSet()
    };

    // vendidosAte: null = todas as vendas (v1); com data = só os pedidos criados até ela (v2 em diante)
    private async Task<(List<LivroResumo>, List<ClienteTreino>, Dictionary<int, int>)> CarregarAsync(
        string prefixoClientes, DateTime? vendidosAte, CancellationToken ct)
    {
        var catalogo = await _db.Livros.AsNoTracking()
            .Select(l => new LivroResumo(l.Id, l.Titulo, l.Autor, l.Categoria, l.NumeroPaginas, l.Sinopse,
                l.Ativo && l.QuantidadeEstoque > 0))
            .ToListAsync(ct);
        var porId = catalogo.ToDictionary(l => l.Id);

        var clientesDb = await _db.Clientes.AsNoTracking()
            .Where(c => c.Ativo && c.Codigo.StartsWith(prefixoClientes))
            .Select(c => new { c.Id, c.Codigo })
            .ToListAsync(ct);
        var ids = clientesDb.Select(c => c.Id).ToList();

        var preferencias = await _db.PreferenciasCliente.AsNoTracking()
            .Where(p => ids.Contains(p.ClienteId))
            .ToListAsync(ct);

        var compras = await _db.Pedidos.AsNoTracking()
            .Where(p => ids.Contains(p.ClienteId) && StatusCompra.Contains(p.Status))
            .SelectMany(p => p.Itens.Select(i => new { p.ClienteId, i.LivroId, p.DataCriacao }))
            .ToListAsync(ct);

        // Popularidade usa todas as vendas da loja (até vendidosAte, quando informado)
        var vendidos = await _db.Pedidos.AsNoTracking()
            .Where(p => StatusCompra.Contains(p.Status) && (vendidosAte == null || p.DataCriacao <= vendidosAte))
            .SelectMany(p => p.Itens)
            .GroupBy(i => i.LivroId)
            .Select(g => new { LivroId = g.Key, Total = g.Sum(i => i.Quantidade) })
            .ToDictionaryAsync(x => x.LivroId, x => x.Total, ct);

        var clientes = clientesDb.Select(c => new ClienteTreino(
            c.Codigo,
            preferencias.Where(p => p.ClienteId == c.Id).ToList(),
            compras.Where(x => x.ClienteId == c.Id && porId.ContainsKey(x.LivroId))
                   .Select(x => new CompraHistorico(porId[x.LivroId], x.DataCriacao))
                   .ToList())).ToList();

        return (catalogo, clientes, vendidos);
    }
}
