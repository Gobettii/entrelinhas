using Microsoft.EntityFrameworkCore;
using Entrelinhas.Api.Data;
using Entrelinhas.Api.DTOs;
using Entrelinhas.Api.Exceptions;
using Entrelinhas.Api.Models;

namespace Entrelinhas.Api.Services;

public interface ICarrinhoService
{
    Task<CarrinhoResponseDto> ObterAsync(int clienteId);
    Task<CarrinhoResponseDto> AdicionarAsync(int clienteId, ItemCarrinhoCreateDto dto);
    Task<CarrinhoResponseDto> AlterarQuantidadeAsync(int clienteId, int livroId, int quantidade);
    Task<CarrinhoResponseDto> RemoverAsync(int clienteId, int livroId);
    Task<CarrinhoResponseDto> ReadicionarAsync(int clienteId, int livroId);
    Task<CarrinhoResponseDto> LimparAsync(int clienteId);
    Task<CarrinhoResponseDto> SimularExpiracaoAsync(int clienteId, int minutosRestantes);
}

// Carrinho no servidor com bloqueio temporário dos itens (RN0044, RN0045, RNF0042) e revalidação do estoque (RN0032)
public class CarrinhoService : ICarrinhoService
{
    private readonly ApplicationDbContext _context;
    private readonly IEstoqueService _estoque;
    private readonly int _tempoBloqueioMinutos;
    private readonly int _avisoAntesMinutos;

    public CarrinhoService(ApplicationDbContext context, IEstoqueService estoque, IConfiguration configuracao)
    {
        _context = context;
        _estoque = estoque;
        // RN0044: prazo parametrizado
        _tempoBloqueioMinutos = configuracao.GetValue("Carrinho:TempoBloqueioMinutos", 30);
        _avisoAntesMinutos = configuracao.GetValue("Carrinho:AvisoAntesMinutos", 5);
    }

    // A expiração é avaliada ao ler o carrinho; itens ativos são revalidados contra o estoque (RN0032)
    public async Task<CarrinhoResponseDto> ObterAsync(int clienteId)
    {
        var itens = await ItensDoCliente(clienteId);
        var agora = DateTime.UtcNow;
        var ativos = itens.Where(i => i.ExpiraEm > agora).ToList();

        var avisos = new List<string>();
        if (ativos.Count > 0)
        {
            var disponivel = await _estoque.DisponivelAsync(ativos.Select(i => i.LivroId), clienteId);
            foreach (var item in ativos)
                AjustarAoEstoque(item, disponivel.GetValueOrDefault(item.LivroId), avisos);
            if (avisos.Count > 0)
                await _context.SaveChangesAsync();
        }

        return await MontarAsync(clienteId, avisos);
    }

    // RF0031 / RF0032 / RN0031 / RN0044: incluir bloqueia o item e renova o prazo de todo o carrinho
    public async Task<CarrinhoResponseDto> AdicionarAsync(int clienteId, ItemCarrinhoCreateDto dto)
    {
        _context.UsuarioResponsavel = $"Cliente {clienteId}"; // RNF0012
        await GarantirCliente(clienteId);
        if (dto.Quantidade < 1)
            throw new ValidacaoException("A quantidade deve ser de pelo menos 1.");

        var livro = await _context.Livros.FindAsync(dto.LivroId)
            ?? throw new ValidacaoException("Livro não encontrado.");

        var itens = await ItensDoCliente(clienteId);
        var agora = DateTime.UtcNow;
        var existente = itens.FirstOrDefault(i => i.LivroId == livro.Id);
        // um item expirado volta com a quantidade pedida agora
        var quantidadeFinal = existente != null && existente.ExpiraEm > agora
            ? existente.Quantidade + dto.Quantidade
            : dto.Quantidade;

        var disponivel = (await _estoque.DisponivelAsync([livro.Id], clienteId)).GetValueOrDefault(livro.Id);
        ValidarEstoque(livro, quantidadeFinal, disponivel);

        if (existente == null)
        {
            existente = new ItemCarrinho { ClienteId = clienteId, LivroId = livro.Id, Livro = livro };
            _context.ItensCarrinho.Add(existente);
            itens.Add(existente);
        }
        existente.Quantidade = quantidadeFinal;
        existente.IncluidoEm = agora;
        existente.ExpiraEm = agora; // reativado pelo RenovarPrazo abaixo

        RenovarPrazo(itens, existente, agora);
        await _context.SaveChangesAsync();
        return await MontarAsync(clienteId, []);
    }

    // RF0032: alterar a quantidade de um item ainda bloqueado
    public async Task<CarrinhoResponseDto> AlterarQuantidadeAsync(int clienteId, int livroId, int quantidade)
    {
        _context.UsuarioResponsavel = $"Cliente {clienteId}"; // RNF0012
        var itens = await ItensDoCliente(clienteId);
        var item = itens.FirstOrDefault(i => i.LivroId == livroId)
            ?? throw new ValidacaoException("Item não encontrado no carrinho.");
        if (item.ExpiraEm <= DateTime.UtcNow)
            throw new ValidacaoException($"O prazo de \"{item.Livro!.Titulo}\" expirou. Adicione o item novamente ao carrinho.");

        if (quantidade <= 0)
        {
            _context.ItensCarrinho.Remove(item);
        }
        else
        {
            var disponivel = (await _estoque.DisponivelAsync([livroId], clienteId)).GetValueOrDefault(livroId);
            ValidarEstoque(item.Livro!, quantidade, disponivel);
            item.Quantidade = quantidade;
        }

        await _context.SaveChangesAsync();
        return await MontarAsync(clienteId, []);
    }

    // RF0031: excluir item do carrinho (ativo ou expirado)
    public async Task<CarrinhoResponseDto> RemoverAsync(int clienteId, int livroId)
    {
        var item = await _context.ItensCarrinho.FirstOrDefaultAsync(i => i.ClienteId == clienteId && i.LivroId == livroId);
        if (item != null)
        {
            _context.ItensCarrinho.Remove(item);
            await _context.SaveChangesAsync();
        }
        return await MontarAsync(clienteId, []);
    }

    // RNF0042: o item removido pelo prazo é adicionado novamente e volta a ser bloqueado (RN0044),
    // com a quantidade revalidada contra o estoque atual (RN0032)
    public async Task<CarrinhoResponseDto> ReadicionarAsync(int clienteId, int livroId)
    {
        _context.UsuarioResponsavel = $"Cliente {clienteId}"; // RNF0012
        var itens = await ItensDoCliente(clienteId);
        var item = itens.FirstOrDefault(i => i.LivroId == livroId)
            ?? throw new ValidacaoException("Item não encontrado no carrinho.");

        var agora = DateTime.UtcNow;
        var avisos = new List<string>();
        if (item.ExpiraEm <= agora)
        {
            var disponivel = (await _estoque.DisponivelAsync([livroId], clienteId)).GetValueOrDefault(livroId);
            if (AjustarAoEstoque(item, disponivel, avisos))
            {
                item.IncluidoEm = agora;
                RenovarPrazo(itens, item, agora);
            }
            await _context.SaveChangesAsync();
        }

        return await MontarAsync(clienteId, avisos);
    }

    public async Task<CarrinhoResponseDto> LimparAsync(int clienteId)
    {
        var itens = await _context.ItensCarrinho.Where(i => i.ClienteId == clienteId).ToListAsync();
        _context.ItensCarrinho.RemoveRange(itens);
        await _context.SaveChangesAsync();
        return await MontarAsync(clienteId, []);
    }

    // Somente em Development: antecipa o fim do prazo (0 = já expirado) para os testes do RN0044 / RNF0042
    public async Task<CarrinhoResponseDto> SimularExpiracaoAsync(int clienteId, int minutosRestantes)
    {
        var itens = await ItensDoCliente(clienteId);
        var agora = DateTime.UtcNow;
        var novoPrazo = minutosRestantes <= 0 ? agora.AddSeconds(-1) : agora.AddMinutes(minutosRestantes);
        foreach (var item in itens.Where(i => i.ExpiraEm > agora))
            item.ExpiraEm = novoPrazo;
        await _context.SaveChangesAsync();
        return await MontarAsync(clienteId, []);
    }

    // ---------- auxiliares ----------

    private Task<List<ItemCarrinho>> ItensDoCliente(int clienteId) => _context.ItensCarrinho
        .Include(i => i.Livro)
        .Where(i => i.ClienteId == clienteId)
        .ToListAsync();

    private async Task GarantirCliente(int clienteId)
    {
        if (!await _context.Clientes.AnyAsync(c => c.Id == clienteId))
            throw new ValidacaoException("Cliente não encontrado.");
    }

    // RN0031: mesmas mensagens exibidas pelo catálogo
    private static void ValidarEstoque(Livro livro, int quantidade, int disponivel)
    {
        if (disponivel <= 0)
            throw new ValidacaoException($"O livro \"{livro.Titulo}\" não está disponível em estoque.");
        if (quantidade > disponivel)
            throw new ValidacaoException($"Quantidade acima do estoque disponível ({disponivel}) para \"{livro.Titulo}\".");
    }

    // RN0032: ajusta a quantidade ou retira o item; devolve false quando o item saiu do carrinho
    private bool AjustarAoEstoque(ItemCarrinho item, int disponivel, List<string> avisos)
    {
        if (disponivel <= 0)
        {
            _context.ItensCarrinho.Remove(item);
            avisos.Add($"\"{item.Livro!.Titulo}\" não está mais disponível em estoque e foi retirado do carrinho.");
            return false;
        }
        if (item.Quantidade > disponivel)
        {
            avisos.Add($"A quantidade de \"{item.Livro!.Titulo}\" foi ajustada para {disponivel}, conforme o estoque disponível.");
            item.Quantidade = disponivel;
        }
        return true;
    }

    // RN0044: o prazo é relativo ao último item incluído e vale para todos os itens bloqueados
    private void RenovarPrazo(List<ItemCarrinho> itens, ItemCarrinho incluido, DateTime agora)
    {
        var novoPrazo = agora.AddMinutes(_tempoBloqueioMinutos);
        foreach (var item in itens.Where(i => i == incluido || i.ExpiraEm > agora))
            item.ExpiraEm = novoPrazo;
    }

    private async Task<CarrinhoResponseDto> MontarAsync(int clienteId, List<string> avisos)
    {
        var itens = await _context.ItensCarrinho
            .AsNoTracking()
            .Include(i => i.Livro)
            .Where(i => i.ClienteId == clienteId)
            .OrderBy(i => i.Id)
            .ToListAsync();
        var agora = DateTime.UtcNow;
        var ativos = itens.Where(i => i.ExpiraEm > agora).ToList();

        return new CarrinhoResponseDto
        {
            ClienteId = clienteId,
            Itens = itens.Select(i => new ItemCarrinhoResponseDto
            {
                LivroId = i.LivroId,
                Titulo = i.Livro?.Titulo ?? string.Empty,
                PrecoUnitario = i.Livro?.PrecoVenda ?? 0,
                Quantidade = i.Quantidade,
                ExpiraEm = i.ExpiraEm,
                Expirado = i.ExpiraEm <= agora
            }).ToList(),
            ExpiraEm = ativos.Count > 0 ? ativos.Max(i => i.ExpiraEm) : null,
            TempoBloqueioMinutos = _tempoBloqueioMinutos,
            AvisoAntesMinutos = _avisoAntesMinutos,
            Avisos = avisos
        };
    }
}
