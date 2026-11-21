using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Entrelinhas.Api.Data;
using Entrelinhas.Api.DTOs;
using Entrelinhas.Api.Exceptions;
using Entrelinhas.Api.Models;
using Entrelinhas.Api.Services.Chatbot;

namespace Entrelinhas.Api.Services;

public interface IPreferenciaService
{
    Task<List<PreferenciaResponseDto>> ListarAsync(int clienteId);
    Task<PreferenciaResponseDto> AdicionarAsync(int clienteId, PreferenciaCreateDto dto);
    Task RemoverAsync(int clienteId, int id);
    Task<OpcoesPreferenciaDto> OpcoesAsync();
}

// RNF0044 (IA): preferências de leitura (Perfil + conversa). Só entra no prompt o que o cliente confirmou.
public class PreferenciaService : IPreferenciaService
{
    public const int LimitePorTipo = 5;

    // Ordem alfabética do português (acentos junto da letra base), para a tela
    private static readonly StringComparer OrdemPtBr = StringComparer.Create(new CultureInfo("pt-BR"), ignoreCase: false);

    private readonly ApplicationDbContext _context;

    public PreferenciaService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<PreferenciaResponseDto>> ListarAsync(int clienteId)
    {
        await GarantirClienteAtivoAsync(clienteId);

        var preferencias = await _context.PreferenciasCliente.AsNoTracking()
            .Where(p => p.ClienteId == clienteId)
            .ToListAsync();

        return preferencias
            .OrderBy(p => p.Tipo == TipoPreferencia.Categoria ? 0 : 1)
            .ThenBy(p => p.Valor, OrdemPtBr)
            .Select(ParaDto)
            .ToList();
    }

    public async Task<PreferenciaResponseDto> AdicionarAsync(int clienteId, PreferenciaCreateDto dto)
    {
        await GarantirClienteAtivoAsync(clienteId);

        var tipo = LerTipo(dto.Tipo);
        var origem = LerOrigem(dto.Origem);
        var valor = (dto.Valor ?? string.Empty).Trim();
        if (valor.Length == 0) throw new ValidacaoException("Informe o valor da preferência.");

        var canonico = Canonico(await ValoresDoCatalogoAsync(tipo), valor)
            ?? throw new ValidacaoException(tipo == TipoPreferencia.Categoria
                ? "Categoria não encontrada no catálogo."
                : "Autor não encontrado no catálogo.");

        var doTipo = await _context.PreferenciasCliente
            .Where(p => p.ClienteId == clienteId && p.Tipo == tipo)
            .ToListAsync();

        // Idempotente: devolve a existente, sem duplicar e sem trocar a origem original
        var existente = doTipo.FirstOrDefault(p => Mesmo(p.Valor, canonico));
        if (existente is not null) return ParaDto(existente);

        if (doTipo.Count >= LimitePorTipo)
        {
            throw new ValidacaoException(tipo == TipoPreferencia.Categoria
                ? $"Você já tem {LimitePorTipo} categorias preferidas. Remova uma para adicionar outra."
                : $"Você já tem {LimitePorTipo} autores preferidos. Remova um para adicionar outro.");
        }

        var preferencia = new PreferenciaCliente
        {
            ClienteId = clienteId,
            Tipo = tipo,
            Valor = canonico,
            Origem = origem,
            DataCriacao = DateTime.UtcNow
        };
        _context.UsuarioResponsavel = $"Cliente {clienteId}"; // RNF0012
        _context.PreferenciasCliente.Add(preferencia);
        await _context.SaveChangesAsync();

        return ParaDto(preferencia);
    }

    public async Task RemoverAsync(int clienteId, int id)
    {
        var preferencia = await _context.PreferenciasCliente
            .FirstOrDefaultAsync(p => p.Id == id && p.ClienteId == clienteId)
            ?? throw new KeyNotFoundException("Preferência não encontrada.");

        _context.UsuarioResponsavel = $"Cliente {clienteId}"; // RNF0012
        _context.PreferenciasCliente.Remove(preferencia);
        await _context.SaveChangesAsync();
    }

    public async Task<OpcoesPreferenciaDto> OpcoesAsync() => new()
    {
        Categorias = await ValoresDoCatalogoAsync(TipoPreferencia.Categoria),
        Autores = await ValoresDoCatalogoAsync(TipoPreferencia.Autor)
    };

    // Valor como está no catálogo, comparando sem acento, maiúscula ou pontuação; null se não existir
    public static string? Canonico(IEnumerable<string> valoresDoCatalogo, string? valor)
    {
        var procurado = TextoNormalizador.Normalizar(valor);
        if (procurado.Length == 0) return null;
        return valoresDoCatalogo.FirstOrDefault(v => TextoNormalizador.Normalizar(v) == procurado);
    }

    public static bool Mesmo(string a, string b) => TextoNormalizador.Normalizar(a) == TextoNormalizador.Normalizar(b);

    // Categorias ou autores distintos dos livros ATIVOS (a tela nunca oferece algo que o POST recusaria)
    private async Task<List<string>> ValoresDoCatalogoAsync(TipoPreferencia tipo)
    {
        var valores = tipo == TipoPreferencia.Categoria
            ? await _context.Livros.AsNoTracking().Where(l => l.Ativo).Select(l => l.Categoria).Distinct().ToListAsync()
            : await _context.Livros.AsNoTracking().Where(l => l.Ativo).Select(l => l.Autor).Distinct().ToListAsync();

        return valores
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .OrderBy(v => v, OrdemPtBr)
            .ToList();
    }

    private async Task GarantirClienteAtivoAsync(int clienteId)
    {
        if (!await _context.Clientes.AnyAsync(c => c.Id == clienteId && c.Ativo))
            throw new KeyNotFoundException("Cliente não encontrado.");
    }

    private static TipoPreferencia LerTipo(string? tipo) =>
        Enum.TryParse<TipoPreferencia>(tipo, ignoreCase: true, out var t) && Enum.IsDefined(t) && !int.TryParse(tipo, out _)
            ? t
            : throw new ValidacaoException("O tipo da preferência deve ser Categoria ou Autor.");

    private static OrigemPreferencia LerOrigem(string? origem) =>
        Enum.TryParse<OrigemPreferencia>(origem, ignoreCase: true, out var o) && Enum.IsDefined(o) && !int.TryParse(origem, out _)
            ? o
            : throw new ValidacaoException("A origem da preferência deve ser Perfil ou Conversa.");

    private static PreferenciaResponseDto ParaDto(PreferenciaCliente p) => new()
    {
        Id = p.Id,
        Tipo = p.Tipo.ToString(),
        Valor = p.Valor,
        Origem = p.Origem.ToString()
    };
}
