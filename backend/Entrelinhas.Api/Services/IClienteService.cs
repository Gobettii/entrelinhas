
namespace Entrelinhas.Api.Services;
using Entrelinhas.Api.DTOs;
using Entrelinhas.Api.Models;   

public interface IClienteService
{
    Task<ClienteResponseDto> CriarAsync(ClienteCreateDto clienteCreateDto);
    Task<List<ClienteResponseDto>> ConsultarAsync();
    Task<ClienteResponseDto?> ConsultarPorIdAsync(int id);
    Task AtualizarAsync(ClienteUpdateDto clienteUpdateDto, int id);
    Task InativarAsync(int id);
    Task ReativarAsync(int id);
    Task<EnderecoResponseDto> AdicionarEnderecoAsync(EnderecoDto enderecoCreateDto, int clienteId);
}