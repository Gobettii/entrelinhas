using Microsoft.AspNetCore.Mvc;
using Entrelinhas.Api.Services;

namespace Entrelinhas.Api.Controllers;

// Apoio a testes e demonstração: existe só em Development (decisão declarada)
[ApiController]
[Route("api/dev")]
public class DevController : ControllerBase
{
    private readonly ISeedAnaliseService _seedAnalise;
    private readonly IWebHostEnvironment _ambiente;

    public DevController(ISeedAnaliseService seedAnalise, IWebHostEnvironment ambiente)
    {
        _seedAnalise = seedAnalise;
        _ambiente = ambiente;
    }

    // Massa de dados da análise de vendas (RF0055); idempotente
    [HttpPost("seed-analise")]
    public async Task<IActionResult> SeedAnalise()
    {
        if (!_ambiente.IsDevelopment())
            return NotFound();
        return Ok(await _seedAnalise.GerarAsync());
    }
}
