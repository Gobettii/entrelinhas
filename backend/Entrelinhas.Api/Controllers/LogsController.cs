using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Entrelinhas.Api.Data;

namespace Entrelinhas.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class LogsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public LogsController(ApplicationDbContext context)
    {
        _context = context;
    }

    // RNF0012 - consulta ao log das operações de escrita
    [HttpGet]
    public async Task<IActionResult> Consultar([FromQuery] string? entidade, [FromQuery] int limite = 20)
    {
        var query = _context.LogsOperacao.AsQueryable();
        if (!string.IsNullOrWhiteSpace(entidade))
        {
            query = query.Where(l => l.Entidade == entidade);
        }
        var logs = await query.OrderByDescending(l => l.Id).Take(Math.Clamp(limite, 1, 100)).ToListAsync();
        return Ok(logs);
    }
}