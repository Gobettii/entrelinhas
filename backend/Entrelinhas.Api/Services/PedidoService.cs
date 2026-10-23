using Microsoft.EntityFrameworkCore;
using Entrelinhas.Api.Data;
using Entrelinhas.Api.DTOs;
using Entrelinhas.Api.Exceptions;
using Entrelinhas.Api.Models;

namespace Entrelinhas.Api.Services;

public interface IPedidoService
{
    Task<PedidoResponseDto> CriarAsync(PedidoCreateDto dto);
    Task<PedidoResponseDto?> ObterPorIdAsync(int id);
    Task<List<PedidoResponseDto>> ConsultarAsync(int? clienteId, string? status);
    Task<PedidoResponseDto> DespacharAsync(int id);
    Task<PedidoResponseDto> ConfirmarEntregaAsync(int id);
}

public class PedidoService : IPedidoService
{
    private const decimal ValorMinimoPorCartao = 10.00m;
    private readonly ApplicationDbContext _context;
    private readonly IEstoqueService _estoque;

    public PedidoService(ApplicationDbContext context, IEstoqueService estoque)
    {
        _context = context;
        _estoque = estoque;
    }

    public async Task<PedidoResponseDto> CriarAsync(PedidoCreateDto dto)
    {
        _context.UsuarioResponsavel = $"Cliente {dto.ClienteId}"; // RNF0012

        var cliente = await _context.Clientes
            .Include(c => c.Enderecos)
            .Include(c => c.Cartoes)
            .FirstOrDefaultAsync(c => c.Id == dto.ClienteId)
            ?? throw new ValidacaoException("Cliente não encontrado.");

        // ---------- Itens e estoque (RF0033, RN0031) ----------
        if (dto.Itens.Count == 0)
            throw new ValidacaoException("O pedido deve ter ao menos um item.");

        var itensAgrupados = dto.Itens
            .GroupBy(i => i.LivroId)
            .Select(g => new { LivroId = g.Key, Quantidade = g.Sum(i => i.Quantidade) })
            .ToList();
        var livroIds = itensAgrupados.Select(i => i.LivroId).ToList();
        var livros = await _context.Livros
            .Where(l => livroIds.Contains(l.Id))
            .ToDictionaryAsync(l => l.Id);

        // RN0032: revalida na finalização. Estoque disponível = estoque - carrinhos ativos de outros clientes
        // (RN0044) - itens de pedidos ainda EM PROCESSAMENTO (a baixa real só acontece na aprovação, RN0028)
        var disponiveis = await _estoque.DisponivelAsync(livroIds, dto.ClienteId);

        var itens = new List<ItemPedido>();
        foreach (var item in itensAgrupados)
        {
            if (!livros.TryGetValue(item.LivroId, out var livro))
                throw new ValidacaoException($"Livro {item.LivroId} não encontrado.");
            if (item.Quantidade <= 0)
                throw new ValidacaoException($"A quantidade de \"{livro.Titulo}\" deve ser maior que zero.");
            var disponivel = disponiveis.GetValueOrDefault(livro.Id);
            if (disponivel <= 0)
                throw new ValidacaoException($"O livro \"{livro.Titulo}\" não está disponível em estoque.");
            if (item.Quantidade > disponivel)
                throw new ValidacaoException(
                    $"A quantidade de \"{livro.Titulo}\" é superior ao estoque disponível ({disponivel}).");

            itens.Add(new ItemPedido
            {
                LivroId = livro.Id,
                Livro = livro,
                Quantidade = item.Quantidade,
                PrecoUnitario = livro.PrecoVenda
            });
        }
        var subtotal = itens.Sum(i => i.PrecoUnitario * i.Quantidade);

        // ---------- Endereço de entrega (RF0035, RN0023) ----------
        EnderecoEntregaPedido entrega;
        if (dto.EnderecoEntregaId != null)
        {
            var existente = cliente.Enderecos
                .FirstOrDefault(e => e.Id == dto.EnderecoEntregaId && e.Tipo == TipoEndereco.Entrega)
                ?? throw new ValidacaoException("Endereço de entrega não encontrado no perfil do cliente.");
            entrega = ParaEntrega(existente);
        }
        else if (dto.NovoEnderecoEntrega != null)
        {
            var novo = dto.NovoEnderecoEntrega;
            ValidarEndereco(novo, dto.IncorporarEnderecoAoPerfil);
            entrega = ParaEntrega(novo);

            if (dto.IncorporarEnderecoAoPerfil)
            {
                cliente.Enderecos.Add(new Endereco
                {
                    Nome = novo.Nome,
                    Tipo = TipoEndereco.Entrega,
                    TipoResidencia = novo.TipoDeResidencia,
                    TipoLogradouro = novo.TipoLogradouro,
                    Logradouro = novo.Logradouro,
                    Numero = novo.Numero,
                    Complemento = novo.Complemento,
                    Bairro = novo.Bairro,
                    Cidade = novo.Cidade,
                    Estado = novo.Estado,
                    Cep = novo.Cep,
                    Pais = novo.Pais,
                    Observacoes = novo.Observacao
                });
            }
        }
        else
        {
            throw new ValidacaoException("Informe um endereço de entrega.");
        }

        // ---------- Frete (RF0034) ----------
        var frete = FreteCalculator.Calcular(entrega.Cep, itens.Sum(i => i.Quantidade));
        var total = subtotal + frete;

        // ---------- Cupons (RN0033) ----------
        var codigos = dto.CodigosCupons
            .Select(c => c.Trim().ToUpper())
            .Where(c => c != "")
            .ToList();
        if (codigos.Distinct().Count() != codigos.Count)
            throw new ValidacaoException("Um mesmo cupom não pode ser utilizado mais de uma vez.");

        var cupons = await _context.Cupons.Where(c => codigos.Contains(c.Codigo)).ToListAsync();
        if (cupons.Count != codigos.Count)
            throw new ValidacaoException("Um ou mais cupons informados são inválidos.");

        foreach (var cupom in cupons)
        {
            if (cupom.Utilizado)
                throw new ValidacaoException($"O cupom {cupom.Codigo} já foi utilizado.");
            if (cupom.Tipo == TipoCupom.Troca && cupom.ClienteId != cliente.Id)
                throw new ValidacaoException($"O cupom {cupom.Codigo} não pertence a este cliente.");
        }
        if (cupons.Count(c => c.Tipo == TipoCupom.Promocional) > 1)
            throw new ValidacaoException("Apenas um cupom promocional pode ser utilizado por compra.");

        // ---------- Regras de pagamento (RN0034, RN0035, RN0036) ----------
        var somaCupons = cupons.Sum(c => c.Valor);
        var somaCartoes = dto.Cartoes.Sum(c => c.Valor);
        decimal trocaGerada = 0m;

        if (dto.Cartoes.Any(c => c.Valor <= 0))
            throw new ValidacaoException("O valor pago em cada cartão deve ser maior que zero.");

        if (cupons.Count > 0)
        {
            if (somaCupons >= total)
            {
                // RN0036: não se aceitam cupons desnecessários
                foreach (var cupom in cupons)
                {
                    if (somaCupons - cupom.Valor >= total)
                        throw new ValidacaoException(
                            $"O cupom {cupom.Codigo} é desnecessário: os demais cupons já cobrem a compra.");
                }
                if (dto.Cartoes.Count > 0)
                    throw new ValidacaoException("Os cupons já cobrem o valor da compra; não informe cartões.");

                trocaGerada = somaCupons - total;
            }
            else
            {
                // RN0035: cupons pelo valor máximo; o cartão paga só o restante
                // (e, neste caso, pode ser inferior a R$ 10,00)
                var restante = total - somaCupons;
                if (dto.Cartoes.Count == 0)
                    throw new ValidacaoException($"O valor restante de R$ {restante:F2} deve ser pago com cartão de crédito.");
                if (Math.Round(somaCartoes, 2) != Math.Round(restante, 2))
                    throw new ValidacaoException($"A soma dos cartões deve ser R$ {restante:F2}, o valor restante após os cupons.");
            }
        }
        else
        {
            if (dto.Cartoes.Count == 0)
                throw new ValidacaoException("Informe ao menos uma forma de pagamento.");
            if (Math.Round(somaCartoes, 2) != Math.Round(total, 2))
                throw new ValidacaoException($"A soma dos cartões deve ser igual ao total da compra (R$ {total:F2}).");
            // RN0034: valor mínimo por cartão
            if (dto.Cartoes.Any(c => c.Valor < ValorMinimoPorCartao))
                throw new ValidacaoException("O valor mínimo para pagamento em cada cartão é R$ 10,00.");
        }

        // ---------- Cartões (RF0036, RN0024, RN0025) ----------
        var pagamentos = new List<PagamentoPedido>();
        var numerosCartoes = new List<string>(); // enviados à operadora (RN0037), não são gravados no pedido
        foreach (var cupom in cupons)
        {
            pagamentos.Add(new PagamentoPedido
            {
                Tipo = cupom.Tipo == TipoCupom.Troca ? TipoPagamento.CupomTroca : TipoPagamento.CupomPromocional,
                Valor = cupom.Valor,
                Descricao = $"Cupom {cupom.Codigo}"
            });
        }

        foreach (var pagamento in dto.Cartoes)
        {
            string descricao;
            if (pagamento.CartaoId != null)
            {
                var cartao = cliente.Cartoes.FirstOrDefault(c => c.Id == pagamento.CartaoId)
                    ?? throw new ValidacaoException("Cartão não encontrado no perfil do cliente.");
                descricao = $"{cartao.Bandeira} final {Final(cartao.NumeroCartao)}";
                numerosCartoes.Add(cartao.NumeroCartao);
            }
            else if (pagamento.NovoCartao != null)
            {
                var novo = pagamento.NovoCartao;
                if (string.IsNullOrWhiteSpace(novo.Numero) || string.IsNullOrWhiteSpace(novo.NomeTitular) ||
                    string.IsNullOrWhiteSpace(novo.Bandeira) || string.IsNullOrWhiteSpace(novo.CodigoSeguranca))
                    throw new ValidacaoException(
                        "O cartão deve ter número, nome impresso, bandeira e código de segurança.");

                var bandeiraValida = await _context.Bandeiras
                    .AnyAsync(b => b.Nome.ToLower() == novo.Bandeira.ToLower());
                if (!bandeiraValida)
                    throw new ValidacaoException($"A bandeira {novo.Bandeira} não é válida.");

                if (pagamento.IncorporarAoPerfil)
                {
                    cliente.Cartoes.Add(new CartaoCredito
                    {
                        NumeroCartao = novo.Numero,
                        NomeImpresso = novo.NomeTitular,
                        DataValidade = novo.DataValidade,
                        Bandeira = novo.Bandeira,
                        CodigoSeguranca = novo.CodigoSeguranca,
                        Preferencial = false
                    });
                }
                descricao = $"{novo.Bandeira} final {Final(novo.Numero)}";
                numerosCartoes.Add(novo.Numero);
            }
            else
            {
                throw new ValidacaoException("Informe o cartão (cadastrado ou novo) de cada pagamento.");
            }

            pagamentos.Add(new PagamentoPedido
            {
                Tipo = TipoPagamento.CartaoCredito,
                Valor = pagamento.Valor,
                Descricao = descricao
            });
        }

        // Uma única transação: tudo ou nada, com as duas etapas gravadas
        await using var transacao = await _context.Database.BeginTransactionAsync();

        // ---------- Etapa 1: registro do pedido EM PROCESSAMENTO (RF0038) ----------
        var agora = DateTime.UtcNow;
        var pedido = new Pedido
        {
            ClienteId = cliente.Id,
            DataCriacao = agora,
            Status = StatusPedido.EmProcessamento,
            Subtotal = subtotal,
            Frete = frete,
            Total = total,
            EnderecoEntrega = entrega,
            Itens = itens,
            Pagamentos = pagamentos,
            Historico = { NovoHistorico(StatusPedido.EmProcessamento, agora, "Pedido finalizado pelo cliente.") }
        };
        _context.Pedidos.Add(pedido);

        foreach (var cupom in cupons)
        {
            cupom.Utilizado = true;
        }

        await _context.SaveChangesAsync();

        // ---------- Etapa 2: validação na operadora (RN0037) -> APROVADA ou REPROVADA (RN0038) ----------
        var resultado = OperadoraSimulada.Validar(cliente.Id, numerosCartoes, cupons);
        pedido.Status = resultado.Aprovada ? StatusPedido.Aprovada : StatusPedido.Reprovada;
        pedido.Historico.Add(NovoHistorico(pedido.Status, DateTime.UtcNow, resultado.Motivo));

        if (resultado.Aprovada)
        {
            // RF0053 / RN0028: baixa no estoque só na aprovação
            foreach (var item in itens)
            {
                item.Livro!.QuantidadeEstoque -= item.Quantidade;
            }

            // Os livros comprados saem do carrinho do cliente e deixam de estar bloqueados (RN0044)
            var noCarrinho = await _context.ItensCarrinho
                .Where(c => c.ClienteId == cliente.Id && livroIds.Contains(c.LivroId))
                .ToListAsync();
            _context.ItensCarrinho.RemoveRange(noCarrinho);

            // RN0036: cupom de troca com a diferença, gerado só na aprovação
            if (trocaGerada > 0)
            {
                pedido.CupomTrocaGerado = new Cupom
                {
                    Codigo = "TROCA-" + Guid.NewGuid().ToString("N")[..8].ToUpper(),
                    Tipo = TipoCupom.Troca,
                    Valor = trocaGerada,
                    ClienteId = cliente.Id,
                    Utilizado = false
                };
            }
        }
        else
        {
            // Reprovada: nada baixa do estoque e os cupons usados são liberados
            foreach (var cupom in cupons)
            {
                cupom.Utilizado = false;
            }
        }

        await _context.SaveChangesAsync();
        await transacao.CommitAsync();

        return ParaResponse(pedido);
    }

    public async Task<PedidoResponseDto?> ObterPorIdAsync(int id)
    {
        var pedido = await ConsultaCompleta().FirstOrDefaultAsync(p => p.Id == id);
        return pedido == null ? null : ParaResponse(pedido);
    }

    public async Task<List<PedidoResponseDto>> ConsultarAsync(int? clienteId, string? status)
    {
        var query = ConsultaCompleta();
        if (clienteId != null)
        {
            query = query.Where(p => p.ClienteId == clienteId);
        }
        if (!string.IsNullOrWhiteSpace(status))
        {
            var filtro = Enum.GetValues<StatusPedido>()
                .Where(s => StatusParaTexto(s) == status.Trim().ToUpper())
                .ToList();
            if (filtro.Count == 0)
                throw new ValidacaoException($"Status de pedido inválido: {status}.");
            query = query.Where(p => p.Status == filtro[0]);
        }
        var pedidos = await query.OrderByDescending(p => p.DataCriacao).ToListAsync();
        return pedidos.Select(ParaResponse).ToList();
    }

    // RF0039 / RN0039: o administrador seleciona uma venda APROVADA para entrega
    public Task<PedidoResponseDto> DespacharAsync(int id) =>
        AlterarStatusAdminAsync(id, StatusPedido.Aprovada, StatusPedido.EmTransporte, "Pedido despachado para entrega.");

    // RF0040 / RN0040: o administrador confirma a entrega de uma compra EM TRANSPORTE
    public Task<PedidoResponseDto> ConfirmarEntregaAsync(int id) =>
        AlterarStatusAdminAsync(id, StatusPedido.EmTransporte, StatusPedido.Entregue, "Entrega confirmada.");

    private async Task<PedidoResponseDto> AlterarStatusAdminAsync(
        int id, StatusPedido esperado, StatusPedido novo, string observacao)
    {
        _context.UsuarioResponsavel = "Administrador"; // RNF0012

        var pedido = await ConsultaCompleta().FirstOrDefaultAsync(p => p.Id == id)
            ?? throw new ValidacaoException("Pedido não encontrado.");
        if (pedido.Status != esperado)
            throw new ValidacaoException(
                $"Só é possível mudar para {StatusParaTexto(novo)} um pedido {StatusParaTexto(esperado)}. " +
                $"O pedido #{pedido.Id} está {StatusParaTexto(pedido.Status)}.");

        pedido.Status = novo;
        pedido.Historico.Add(NovoHistorico(novo, DateTime.UtcNow, observacao));
        await _context.SaveChangesAsync();

        return ParaResponse(pedido);
    }

    // ---------- auxiliares ----------

    private IQueryable<Pedido> ConsultaCompleta() => _context.Pedidos
        .Include(p => p.Cliente)
        .Include(p => p.Itens).ThenInclude(i => i.Livro)
        .Include(p => p.Pagamentos)
        .Include(p => p.Historico)
        .Include(p => p.CupomTrocaGerado)
        .AsSplitQuery();

    private static HistoricoStatusPedido NovoHistorico(StatusPedido status, DateTime dataHora, string observacao) => new()
    {
        Status = status,
        DataHora = dataHora,
        Observacao = observacao
    };

    private static void ValidarEndereco(EnderecoDto e, bool incorporar)
    {
        // RN0023: todos obrigatórios, exceto observações
        if (string.IsNullOrWhiteSpace(e.TipoDeResidencia) || string.IsNullOrWhiteSpace(e.TipoLogradouro) ||
            string.IsNullOrWhiteSpace(e.Logradouro) || string.IsNullOrWhiteSpace(e.Numero) ||
            string.IsNullOrWhiteSpace(e.Bairro) || string.IsNullOrWhiteSpace(e.Cep) ||
            string.IsNullOrWhiteSpace(e.Cidade) || string.IsNullOrWhiteSpace(e.Estado) ||
            string.IsNullOrWhiteSpace(e.Pais))
            throw new ValidacaoException(
                "O endereço deve ter tipo de residência, tipo de logradouro, logradouro, número, bairro, CEP, cidade, estado e país.");

        if (incorporar && string.IsNullOrWhiteSpace(e.Nome))
            throw new ValidacaoException("Informe um nome curto para identificar o endereço no perfil.");
    }

    private static EnderecoEntregaPedido ParaEntrega(Endereco e) => new()
    {
        Nome = e.Nome,
        TipoResidencia = e.TipoResidencia,
        TipoLogradouro = e.TipoLogradouro,
        Logradouro = e.Logradouro,
        Numero = e.Numero,
        Complemento = e.Complemento,
        Bairro = e.Bairro,
        Cep = e.Cep,
        Cidade = e.Cidade,
        Estado = e.Estado,
        Pais = e.Pais
    };

    private static EnderecoEntregaPedido ParaEntrega(EnderecoDto e) => new()
    {
        Nome = e.Nome,
        TipoResidencia = e.TipoDeResidencia,
        TipoLogradouro = e.TipoLogradouro,
        Logradouro = e.Logradouro,
        Numero = e.Numero,
        Complemento = e.Complemento,
        Bairro = e.Bairro,
        Cep = e.Cep,
        Cidade = e.Cidade,
        Estado = e.Estado,
        Pais = e.Pais
    };

    private static string Final(string numero) =>
        numero.Length >= 4 ? numero[^4..] : numero;

    internal static string StatusParaTexto(StatusPedido status) => status switch
    {
        StatusPedido.EmProcessamento => "EM PROCESSAMENTO",
        StatusPedido.Aprovada => "APROVADA",
        StatusPedido.Reprovada => "REPROVADA",
        StatusPedido.EmTransporte => "EM TRANSPORTE",
        StatusPedido.Entregue => "ENTREGUE",
        StatusPedido.EmTroca => "EM TROCA",
        StatusPedido.TrocaAutorizada => "TROCA AUTORIZADA",
        StatusPedido.Trocado => "TROCADO",
        _ => status.ToString()
    };

    private static PedidoResponseDto ParaResponse(Pedido p) => new()
    {
        Id = p.Id,
        ClienteId = p.ClienteId,
        ClienteNome = p.Cliente?.Nome ?? string.Empty,
        Status = StatusParaTexto(p.Status),
        DataCriacao = p.DataCriacao,
        Subtotal = p.Subtotal,
        Frete = p.Frete,
        Total = p.Total,
        EnderecoEntrega =
            $"{p.EnderecoEntrega.TipoLogradouro} {p.EnderecoEntrega.Logradouro}, {p.EnderecoEntrega.Numero} - " +
            $"{p.EnderecoEntrega.Bairro}, {p.EnderecoEntrega.Cidade}/{p.EnderecoEntrega.Estado} - CEP {p.EnderecoEntrega.Cep}",
        Itens = p.Itens.Select(i => new ItemPedidoResponseDto
        {
            LivroId = i.LivroId,
            Titulo = i.Livro?.Titulo ?? string.Empty,
            Quantidade = i.Quantidade,
            PrecoUnitario = i.PrecoUnitario
        }).ToList(),
        Pagamentos = p.Pagamentos.Select(x => new PagamentoResponseDto
        {
            Tipo = x.Tipo.ToString(),
            Valor = x.Valor,
            Descricao = x.Descricao
        }).ToList(),
        CupomTrocaGerado = p.CupomTrocaGerado == null ? null : CupomService.ParaDto(p.CupomTrocaGerado),
        Historico = p.Historico
            .OrderBy(h => h.DataHora).ThenBy(h => h.Id)
            .Select(h => new HistoricoStatusResponseDto
            {
                Status = StatusParaTexto(h.Status),
                DataHora = h.DataHora,
                Observacao = h.Observacao
            }).ToList()
    };
}