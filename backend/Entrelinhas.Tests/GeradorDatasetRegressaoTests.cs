using Entrelinhas.Api.Models;
using Entrelinhas.Api.Services.Chatbot;
using Xunit;

namespace Entrelinhas.Tests;

// O dataset v1 precisa continuar reproduzível: o mesmo catálogo, clientes e semente geram exatamente
// o mesmo treino.jsonl. O hash abaixo foi capturado ANTES da extração do banco de perguntas (Passo 9).
public class GeradorDatasetRegressaoTests
{
    // Igual ao HashTreino do manifesto real de C:\ia\dataset-v1 (o catálogo do seed tem os mesmos Ids 1 a 46 do entrelinhas_ia)
    private const string HashTreinoV1 = "0e6514762135bb2f82fe01d01c64b3fe946f80caf93e1303a39b7affe907658c";

    [Fact]
    public async Task OBancoPadraoGeraExatamenteOMesmoTreinoDaV1()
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
            c.Compras.Select(x => new CompraHistorico(
                porTitulo[x.Titulo],
                DateTime.SpecifyKind(DateTime.ParseExact(x.Data, "yyyy-MM-dd", null).AddHours(15), DateTimeKind.Utc))).ToList()
        )).ToList();
        var vendidos = clientes.SelectMany(c => c.Compras).GroupBy(c => c.Livro.Id).ToDictionary(g => g.Key, g => g.Count());
        var opcoes = new OpcoesDataset { Semente = 42, Repeticoes = 2, ClientesForaDoTreino = ChatbotSeedDados.ClientesDaApresentacao.ToHashSet() };

        var resultado = GeradorDataset.Gerar(catalogo, clientes, vendidos, opcoes);
        var pasta = Path.Combine(Path.GetTempPath(), "entrelinhas-regressao-" + Guid.NewGuid());
        try
        {
            var manifesto = await DatasetExportador.ExportarAsync(resultado, clientes, pasta, opcoes, "segredo", DateTime.UnixEpoch);
            Assert.Equal(HashTreinoV1, manifesto.HashTreino);
        }
        finally
        {
            if (Directory.Exists(pasta)) Directory.Delete(pasta, recursive: true);
        }
    }
}
