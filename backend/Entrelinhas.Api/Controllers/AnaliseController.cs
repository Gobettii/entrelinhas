using Microsoft.AspNetCore.Mvc;
using Entrelinhas.Api.Exceptions;
using Entrelinhas.Api.Services;

namespace Entrelinhas.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AnaliseController : ControllerBase
{
    private readonly IAnaliseService _service;

    public AnaliseController(IAnaliseService service)
    {
        _service = service;
    }

    // RF0055 / RF0057: GET /api/analise/vendas?inicio=2026-01&fim=2026-06&categorias=A&categorias=B
    [HttpGet("vendas")]
    [ExigePerfilAdmin]
    public async Task<IActionResult> Vendas(
        [FromQuery] string? inicio, [FromQuery] string? fim, [FromQuery] List<string>? categorias)
    {
        try
        {
            return Ok(await _service.VendasPorCategoriaAsync(inicio, fim, categorias));
        }
        catch (ValidacaoException ex)
        {
            return BadRequest(ex.Message);
        }
    }
}

[ApiController]
[Route("api/[controller]")]
public class CategoriasController : ControllerBase
{
    private readonly IAnaliseService _service;

    public CategoriasController(IAnaliseService service)
    {
        _service = service;
    }

    // RF0057: categorias disponíveis para comparação
    [HttpGet]
    public async Task<IActionResult> Consultar() => Ok(await _service.CategoriasAsync());
}
