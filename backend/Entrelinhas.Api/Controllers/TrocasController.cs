using Microsoft.AspNetCore.Mvc;
using Entrelinhas.Api.DTOs;
using Entrelinhas.Api.Exceptions;
using Entrelinhas.Api.Services;

namespace Entrelinhas.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TrocasController : ControllerBase
{
    private readonly ITrocaService _service;

    public TrocasController(ITrocaService service)
    {
        _service = service;
    }

    [HttpPost]
    public async Task<IActionResult> Solicitar(TrocaCreateDto dto)
    {
        try
        {
            return Ok(await _service.SolicitarAsync(dto));
        }
        catch (ValidacaoException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Consultar([FromQuery] string? status, [FromQuery] int? clienteId, [FromQuery] int? pedidoId)
    {
        try
        {
            return Ok(await _service.ConsultarAsync(status, clienteId, pedidoId));
        }
        catch (ValidacaoException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    // Endpoints de administrador abertos, sem autenticação (decisão declarada)
    [HttpPut("{id}/autorizar")]
    public async Task<IActionResult> Autorizar(int id)
    {
        try
        {
            return Ok(await _service.AutorizarAsync(id));
        }
        catch (ValidacaoException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPut("{id}/confirmar-recebimento")]
    public async Task<IActionResult> ConfirmarRecebimento(int id, ConfirmarRecebimentoDto dto)
    {
        try
        {
            return Ok(await _service.ConfirmarRecebimentoAsync(id, dto));
        }
        catch (ValidacaoException ex)
        {
            return BadRequest(ex.Message);
        }
    }
}
