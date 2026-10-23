
namespace Entrelinhas.Api;
using Entrelinhas.Api.Models;
using Entrelinhas.Api.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;
using Entrelinhas.Api.DTOs; 
using Entrelinhas.Api.Services;
using Entrelinhas.Api.Exceptions;


[ApiController]
[Route("api/[controller]")]
public class ClientesController : ControllerBase
{
    public ClientesController(IClienteService clienteService)
    {
        _clienteService = clienteService;
    }
    private IClienteService _clienteService;
    
   [HttpGet]
    public async Task<IActionResult> Consultar()
    {
        var clientes = await _clienteService.ConsultarAsync();
        return Ok(clientes);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> ConsultarPorId(int id)
    {
        var cliente = await _clienteService.ConsultarPorIdAsync(id);
        return cliente == null ? NotFound() : Ok(cliente);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Alterar(int id, ClienteUpdateDto clienteAtualizado)
    {
        var clienteExistente = await _clienteService.ConsultarPorIdAsync(id);
        if (clienteExistente == null)
        {
            return NotFound();
        }

        try
        {
            await _clienteService.AtualizarAsync(clienteAtualizado, id);
        }
        catch (ValidacaoException ex)
        {
            return BadRequest(ex.Message);
        }

        return Ok(clienteExistente);
    }   

    [HttpPatch("{id}/inativar")]
    public async Task<IActionResult> Inativar(int id)
    {
        var clienteExistente = await _clienteService.ConsultarPorIdAsync(id);
        if (clienteExistente == null)
        {
            return NotFound();
        }

        await _clienteService.InativarAsync(id);

        return NoContent();    
    }

    [HttpPost]
    public async Task<IActionResult> Criar(ClienteCreateDto clienteCreateDto)
    {
        ClienteResponseDto cliente;
        
        try
        {
        cliente = await _clienteService.CriarAsync(clienteCreateDto);
        }
        catch (ValidacaoException ex)
        {
            return BadRequest(ex.Message);
        }
        return Ok(cliente);

         
       
    }

    [HttpPatch("{id}/reativar")]
    public async Task<IActionResult> Reativar(int id)
    {
        var clienteExistente = await _clienteService.ConsultarPorIdAsync(id);
        if (clienteExistente == null)
        {
            return NotFound();
        }

        await _clienteService.ReativarAsync(id);

        return NoContent();
    }

    [HttpPost("{id}/enderecos")]
    public async Task<IActionResult> AdicionarEndereco(int id, EnderecoDto enderecoCreateDto)
    {
    var clienteExistente = await _clienteService.ConsultarPorIdAsync(id);
    if (clienteExistente == null)
    {
        return NotFound();
    }

    var endereco = await _clienteService.AdicionarEnderecoAsync(enderecoCreateDto, id);
    return Ok(endereco);
}
}