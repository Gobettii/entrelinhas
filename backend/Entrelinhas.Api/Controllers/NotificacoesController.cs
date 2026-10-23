using Microsoft.AspNetCore.Mvc;
using Entrelinhas.Api.Exceptions;
using Entrelinhas.Api.Services;

namespace Entrelinhas.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class NotificacoesController : ControllerBase
{
    private readonly INotificacaoService _service;

    public NotificacoesController(INotificacaoService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> Consultar([FromQuery] int clienteId) =>
        Ok(await _service.ConsultarAsync(clienteId));

    [HttpPut("{id}/lida")]
    public async Task<IActionResult> MarcarComoLida(int id)
    {
        try
        {
            return Ok(await _service.MarcarComoLidaAsync(id));
        }
        catch (ValidacaoException ex)
        {
            return BadRequest(ex.Message);
        }
    }
}
