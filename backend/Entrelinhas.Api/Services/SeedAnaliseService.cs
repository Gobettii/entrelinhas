using Microsoft.EntityFrameworkCore;
using Entrelinhas.Api.Data;
using Entrelinhas.Api.DTOs;
using Entrelinhas.Api.Models;

namespace Entrelinhas.Api.Services;

public interface ISeedAnaliseService
{
    Task<SeedAnaliseResponseDto> GerarAsync();
}

// Massa de dados da análise de vendas, só em Development (decisão declarada).
// Idempotente: na segunda chamada não cria nada e devolve o mesmo resumo.
// Os pedidos são gravados direto no banco, com datas de compra fixas, sem passar pelo checkout nem mexer no estoque.
public class SeedAnaliseService : ISeedAnaliseService
{
    public const string EmailCliente = "seed.analise@entrelinhas.com";
    private static readonly DateOnly PrimeiroMes = new(2025, 11, 1);
    private const int QuantidadeMeses = 11; // nov/2025 a set/2026

    private readonly ApplicationDbContext _context;

    public SeedAnaliseService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<SeedAnaliseResponseDto> GerarAsync()
    {
        _context.UsuarioResponsavel = "Seed análise"; // RNF0012

        var cliente = await _context.Clientes.FirstOrDefaultAsync(c => c.Email == EmailCliente);
        if (cliente == null)
        {
            cliente = await CriarMassaAsync();
        }

        return await ResumoAsync(cliente.Id);
    }

    private async Task<Cliente> CriarMassaAsync()
    {
        var cliente = new Cliente
        {
            Codigo = "CLI-SEED-ANALISE",
            Nome = "Cliente Massa Análise",
            Genero = "Feminino",
            DataNascimento = new DateOnly(1988, 3, 14),
            Cpf = "52998224725",
            Email = EmailCliente,
            SenhaHash = "seed",
            TelefoneTipo = "Celular",
            TelefoneDdd = "11",
            TelefoneNumero = "977776666",
            Enderecos =
            {
                Endereco("Casa", TipoEndereco.Cobranca),
                Endereco("Trabalho", TipoEndereco.Entrega)
            },
            Cartoes =
            {
                new CartaoCredito
                {
                    NumeroCartao = "4111111111111111", NomeImpresso = "MASSA ANALISE", Bandeira = "Visa",
                    CodigoSeguranca = "123", Preferencial = true, DataValidade = new DateOnly(2030, 12, 31)
                }
            }
        };
        _context.Clientes.Add(cliente);

        // Livros em três categorias próprias da massa (preço de venda = custo + 30% do grupo Padrão)
        var reino = Livro("O Reino de Vidro", "Fantasia", 40.00m);
        var cronicas = Livro("Crônicas do Vale Partido", "Fantasia", 55.00m);
        var vidas = Livro("Vidas em Papel", "Biografia", 62.50m);
        var versos = Livro("Versos de Inverno", "Poesia", 28.00m);
        _context.Livros.AddRange(reino, cronicas, vidas, versos);

        var entrega = new EnderecoEntregaPedido
        {
            Nome = "Trabalho", TipoResidencia = "Comercial", TipoLogradouro = "Avenida", Logradouro = "Paulista",
            Numero = "1000", Bairro = "Bela Vista", Cep = "01310-100", Cidade = "Sao Paulo", Estado = "SP", Pais = "Brasil"
        };

        for (var k = 0; k < QuantidadeMeses; k++)
        {
            var mes = PrimeiroMes.AddMonths(k);

            // Contam na análise (ENTREGUE)
            AdicionarPedido(cliente, entrega, mes, 10, StatusPedido.Entregue, (reino, k % 3 + 1));
            if (k % 2 == 0)
                AdicionarPedido(cliente, entrega, mes, 15, StatusPedido.Entregue, (vidas, 1));
            if (k % 4 != 3) // alguns meses sem venda de Poesia (RN0073)
                AdicionarPedido(cliente, entrega, mes, 20, StatusPedido.Entregue, (versos, 2), (reino, 1));

            // Não contam: status diferente de ENTREGUE
            AdicionarPedido(cliente, entrega, mes, 5, StatusPedido.Aprovada, (cronicas, 1));
            if (k % 3 == 0)
                AdicionarPedido(cliente, entrega, mes, 8, StatusPedido.Reprovada, (vidas, 2));
            if (k % 2 == 1)
                AdicionarPedido(cliente, entrega, mes, 12, StatusPedido.EmTransporte, (versos, 1));
            if (k == 4)
                AdicionarPedido(cliente, entrega, mes, 25, StatusPedido.Trocado, (cronicas, 2));
        }

        await _context.SaveChangesAsync();
        return cliente;
    }

    // Resumo calculado dos pedidos da massa já gravados: ENTREGUE por categoria e mês (horário de Brasília)
    private async Task<SeedAnaliseResponseDto> ResumoAsync(int clienteId)
    {
        var fuso = TimeZoneInfo.FindSystemTimeZoneById(AnaliseService.FusoHorario);
        var itens = await _context.ItensPedido
            .Where(i => _context.Pedidos.Any(p => p.Id == i.PedidoId && p.ClienteId == clienteId && p.Status == StatusPedido.Entregue))
            .Select(i => new
            {
                i.Livro!.Categoria,
                Data = _context.Pedidos.Where(p => p.Id == i.PedidoId).Select(p => p.DataCriacao).First(),
                Valor = i.PrecoUnitario * i.Quantidade
            })
            .ToListAsync();

        var esperado = itens
            .GroupBy(i => i.Categoria)
            .ToDictionary(
                g => g.Key,
                g => g.GroupBy(i => TimeZoneInfo.ConvertTimeFromUtc(i.Data, fuso).ToString("yyyy-MM"))
                      .ToDictionary(m => m.Key, m => m.Sum(i => i.Valor)));

        return new SeedAnaliseResponseDto
        {
            ClienteId = clienteId,
            Inicio = AnaliseService.FormatarData(PrimeiroMes),
            Fim = AnaliseService.FormatarData(PrimeiroMes.AddMonths(QuantidadeMeses).AddDays(-1)),
            Categorias = ["Biografia", "Fantasia", "Poesia"],
            Esperado = esperado
        };
    }

    // ---------- auxiliares ----------

    private void AdicionarPedido(Cliente cliente, EnderecoEntregaPedido entrega, DateOnly mes, int dia,
        StatusPedido status, params (Livro Livro, int Quantidade)[] itens)
    {
        // 12h no horário de Brasília = 15h UTC, longe da virada do mês
        var data = new DateTime(mes.Year, mes.Month, dia, 15, 0, 0, DateTimeKind.Utc);
        var subtotal = itens.Sum(i => i.Livro.PrecoVenda * i.Quantidade);
        var frete = FreteCalculator.Calcular(entrega.Cep, itens.Sum(i => i.Quantidade));

        var pedido = new Pedido
        {
            Cliente = cliente,
            DataCriacao = data,
            Status = status,
            Subtotal = subtotal,
            Frete = frete,
            Total = subtotal + frete,
            EnderecoEntrega = new EnderecoEntregaPedido
            {
                Nome = entrega.Nome, TipoResidencia = entrega.TipoResidencia, TipoLogradouro = entrega.TipoLogradouro,
                Logradouro = entrega.Logradouro, Numero = entrega.Numero, Bairro = entrega.Bairro, Cep = entrega.Cep,
                Cidade = entrega.Cidade, Estado = entrega.Estado, Pais = entrega.Pais
            },
            Itens = itens.Select(i => new ItemPedido
            {
                Livro = i.Livro, Quantidade = i.Quantidade, PrecoUnitario = i.Livro.PrecoVenda
            }).ToList(),
            Pagamentos =
            {
                new PagamentoPedido { Tipo = TipoPagamento.CartaoCredito, Valor = subtotal + frete, Descricao = "Visa final 1111" }
            }
        };

        // Histórico coerente com o status final
        foreach (var (etapa, horas) in EtapasAte(status).Select((s, i) => (s, i)))
        {
            pedido.Historico.Add(new HistoricoStatusPedido
            {
                Status = etapa,
                DataHora = data.AddHours(horas * 24),
                Observacao = "Massa de dados da análise de vendas."
            });
        }

        _context.Pedidos.Add(pedido);
    }

    private static IEnumerable<StatusPedido> EtapasAte(StatusPedido final) => final switch
    {
        StatusPedido.Reprovada => [StatusPedido.EmProcessamento, StatusPedido.Reprovada],
        StatusPedido.Aprovada => [StatusPedido.EmProcessamento, StatusPedido.Aprovada],
        StatusPedido.EmTransporte => [StatusPedido.EmProcessamento, StatusPedido.Aprovada, StatusPedido.EmTransporte],
        StatusPedido.Entregue => [StatusPedido.EmProcessamento, StatusPedido.Aprovada, StatusPedido.EmTransporte, StatusPedido.Entregue],
        StatusPedido.Trocado => [StatusPedido.EmProcessamento, StatusPedido.Aprovada, StatusPedido.EmTransporte,
                                 StatusPedido.Entregue, StatusPedido.EmTroca, StatusPedido.TrocaAutorizada, StatusPedido.Trocado],
        _ => [final]
    };

    private static Endereco Endereco(string nome, TipoEndereco tipo) => new()
    {
        Nome = nome, Tipo = tipo, TipoResidencia = "Casa", TipoLogradouro = "Avenida", Logradouro = "Paulista",
        Numero = "1000", Bairro = "Bela Vista", Cep = "01310-100", Cidade = "Sao Paulo", Estado = "SP", Pais = "Brasil"
    };

    private static Livro Livro(string titulo, string categoria, decimal custo) => new()
    {
        Codigo = "LIV-SEED-" + Guid.NewGuid().ToString("N")[..6].ToUpper(),
        Autor = "Autor da Massa", Categoria = categoria, Ano = 2024, Titulo = titulo, Editora = "Editora Entrelinhas",
        Edicao = "1", Isbn = "978" + Random.Shared.NextInt64(1_000_000_000, 9_999_999_999), NumeroPaginas = 240,
        Sinopse = $"Livro da massa de dados da análise de vendas ({categoria}).", Altura = 21, Largura = 14, Peso = 0.4m,
        Profundidade = 2, GrupoPrecificacaoId = 1, CodigoBarras = "789" + Random.Shared.NextInt64(1_000_000_000, 9_999_999_999),
        Ativo = true, QuantidadeEstoque = 20, ValorCustoMaximo = custo, PrecoVenda = Math.Round(custo * 1.30m, 2)
    };
}
