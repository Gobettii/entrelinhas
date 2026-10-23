using Microsoft.AspNetCore.Mvc;
using Entrelinhas.Api.DTOs;
using Entrelinhas.Api.Exceptions;
using Entrelinhas.Api.Services;

namespace Entrelinhas.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CuponsController : ControllerBase
{
    private readonly ICupomService _service;

    public CuponsController(ICupomService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> Consultar([FromQuery] int? clienteId) =>
        Ok(await _service.ConsultarDisponiveisAsync(clienteId));

    [HttpPost]
    public async Task<IActionResult> Criar(CupomCreateDto dto)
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
}