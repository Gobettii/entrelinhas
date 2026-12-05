using Microsoft.AspNetCore.Mvc;
using Entrelinhas.Api.DTOs;
using Entrelinhas.Api.Exceptions;
using Entrelinhas.Api.Services;

namespace Entrelinhas.Api.Controllers;

// RNF0044 (IA): preferências de leitura do cliente (Perfil + conversa)
[ApiController]
[Route("api/[controller]")]
public class PreferenciasController : ControllerBase
{
    private readonly IPreferenciaService _service;

    public PreferenciasController(IPreferenciaService service)
    {
        _service = service;
    }

    // Categorias e autores dos livros ativos, para a tela de perfil
    [HttpGet("opcoes")]
    public async Task<IActionResult> Opcoes() => Ok(await _service.OpcoesAsync());

    [HttpGet("{clienteId:int}")]
    public async Task<IActionResult> Listar(int clienteId)
    {
        try
        {
            return Ok(await _service.ListarAsync(clienteId));
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpPost("{clienteId:int}")]
    public async Task<IActionResult> Adicionar(int clienteId, PreferenciaCreateDto dto)
    {
        try
        {
            return Ok(await _service.AdicionarAsync(clienteId, dto));
        }
        catch (ValidacaoException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpDelete("{clienteId:int}/{id:int}")]
    public async Task<IActionResult> Remover(int clienteId, int id)
    {
        try
        {
            await _service.RemoverAsync(clienteId, id);
            return NoContent();
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }
}
