using Microsoft.AspNetCore.Mvc;
using Entrelinhas.Api.DTOs;
using Entrelinhas.Api.Exceptions;
using Entrelinhas.Api.Services;

namespace Entrelinhas.Api.Controllers;

[ApiController]
[Route("api/[controller]/{clienteId}")]
// O carrinho muda com o prazo (RN0044): o navegador não pode reaproveitar uma leitura antiga
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class CarrinhoController : ControllerBase
{
    private readonly ICarrinhoService _service;
    private readonly IWebHostEnvironment _ambiente;

    public CarrinhoController(ICarrinhoService service, IWebHostEnvironment ambiente)
    {
        _service = service;
        _ambiente = ambiente;
    }

    [HttpGet]
    public async Task<IActionResult> Obter(int clienteId) => Ok(await _service.ObterAsync(clienteId));

    [HttpPost("itens")]
    public Task<IActionResult> Adicionar(int clienteId, ItemCarrinhoCreateDto dto) =>
        Executar(() => _service.AdicionarAsync(clienteId, dto));

    [HttpPut("itens/{livroId}")]
    public Task<IActionResult> AlterarQuantidade(int clienteId, int livroId, ItemCarrinhoUpdateDto dto) =>
        Executar(() => _service.AlterarQuantidadeAsync(clienteId, livroId, dto.Quantidade));

    [HttpDelete("itens/{livroId}")]
    public Task<IActionResult> Remover(int clienteId, int livroId) =>
        Executar(() => _service.RemoverAsync(clienteId, livroId));

    [HttpPost("itens/{livroId}/readicionar")]
    public Task<IActionResult> Readicionar(int clienteId, int livroId) =>
        Executar(() => _service.ReadicionarAsync(clienteId, livroId));

    [HttpDelete]
    public Task<IActionResult> Limpar(int clienteId) =>
        Executar(() => _service.LimparAsync(clienteId));

    // Apoio aos testes do RN0044 / RNF0042: existe só em Development (decisão declarada)
    [HttpPost("simular-expiracao")]
    public Task<IActionResult> SimularExpiracao(int clienteId, [FromQuery] int minutosRestantes = 0)
    {
        if (!_ambiente.IsDevelopment())
            return Task.FromResult<IActionResult>(NotFound());
        return Executar(() => _service.SimularExpiracaoAsync(clienteId, minutosRestantes));
    }

    private async Task<IActionResult> Executar(Func<Task<CarrinhoResponseDto>> acao)
    {
        try
        {
            return Ok(await acao());
        }
        catch (ValidacaoException ex)
        {
            return BadRequest(ex.Message);
        }
    }
}
