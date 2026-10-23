using Microsoft.AspNetCore.Mvc;
using Entrelinhas.Api.DTOs;
using Entrelinhas.Api.Exceptions;
using Entrelinhas.Api.Services;

namespace Entrelinhas.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PedidosController : ControllerBase
{
    private readonly IPedidoService _service;

    public PedidosController(IPedidoService service)
    {
        _service = service;
    }

    [HttpPost]
    public async Task<IActionResult> Criar(PedidoCreateDto dto)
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

    [HttpGet("{id}")]
    public async Task<IActionResult> ObterPorId(int id)
    {
        var pedido = await _service.ObterPorIdAsync(id);
        return pedido == null ? NotFound() : Ok(pedido);
    }

    [HttpGet]
    public async Task<IActionResult> Consultar([FromQuery] int? clienteId, [FromQuery] string? status)
    {
        try
        {
            return Ok(await _service.ConsultarAsync(clienteId, status));
        }
        catch (ValidacaoException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    // Endpoints de administrador abertos, sem autenticação (decisão declarada)
    [HttpPut("{id}/despachar")]
    public async Task<IActionResult> Despachar(int id)
    {
        try
        {
            return Ok(await _service.DespacharAsync(id));
        }
        catch (ValidacaoException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPut("{id}/entregar")]
    public async Task<IActionResult> ConfirmarEntrega(int id)
    {
        try
        {
            return Ok(await _service.ConfirmarEntregaAsync(id));
        }
        catch (ValidacaoException ex)
        {
            return BadRequest(ex.Message);
        }
    }
}