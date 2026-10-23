using Microsoft.AspNetCore.Mvc;
using Entrelinhas.Api.Exceptions;
using Entrelinhas.Api.Services;

namespace Entrelinhas.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class FreteController : ControllerBase
{
    // RF0034 - cálculo do frete por CEP (região) e quantidade de itens
    [HttpGet]
    public IActionResult Calcular([FromQuery] string cep, [FromQuery] int quantidade)
    {
        try
        {
            return Ok(new { valor = FreteCalculator.Calcular(cep, quantidade) });
        }
        catch (ValidacaoException ex)
        {
            return BadRequest(ex.Message);
        }
    }
}