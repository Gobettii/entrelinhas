using Microsoft.AspNetCore.Mvc;
using Entrelinhas.Api.DTOs;
using Entrelinhas.Api.Exceptions;
using Entrelinhas.Api.Services;

namespace Entrelinhas.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class LivrosController : ControllerBase
{
    private readonly ILivroService _service;

    public LivrosController(ILivroService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> Consultar([FromQuery] int? clienteId) => Ok(await _service.ConsultarAsync(clienteId));

    [HttpGet("{id}")]
    public async Task<IActionResult> ObterPorId(int id, [FromQuery] int? clienteId)
    {
        var livro = await _service.ObterPorIdAsync(id, clienteId);
        return livro == null ? NotFound() : Ok(livro);
    }

    [HttpPost]
    public async Task<IActionResult> Criar(LivroCreateDto dto)
    {
        try
        {
            return Ok(await _service.CriarAsync(dto));
        }
        catch (ValidacaoException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPost("{id}/estoque")]
    public async Task<IActionResult> RegistrarEntrada(int id, EntradaEstoqueDto dto)
    {
        try
        {
            return Ok(await _service.RegistrarEntradaAsync(id, dto));
        }
        catch (ValidacaoException ex)
        {
            return BadRequest(ex.Message);
        }
    }
}