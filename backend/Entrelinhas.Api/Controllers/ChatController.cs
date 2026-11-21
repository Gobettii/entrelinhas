using Entrelinhas.Api.Exceptions;
using Entrelinhas.Api.Services.Chatbot;
using Microsoft.AspNetCore.Mvc;

namespace Entrelinhas.Api.Controllers;

public sealed record EnviarMensagemRequest(string? Pergunta);

public sealed record FeedbackRequest(bool Util);

// RNF0044 (IA): chat de recomendação, usado pelo perfil cliente.
[ApiController]
[Route("api/[controller]/{clienteId:int}")]
public class ChatController : ControllerBase
{
    private readonly ChatService _chat;

    public ChatController(ChatService chat) => _chat = chat;

    [HttpPost("mensagens")]
    public async Task<ActionResult<RespostaChatDto>> Enviar(int clienteId, [FromBody] EnviarMensagemRequest request, CancellationToken ct)
    {
        try
        {
            return Ok(await _chat.EnviarAsync(clienteId, request.Pergunta, ct));
        }
        catch (ValidacaoException ex) { return BadRequest(ex.Message); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpPost("mensagens/{mensagemId:int}/feedback")]
    public async Task<IActionResult> Avaliar(int clienteId, int mensagemId, [FromBody] FeedbackRequest request, CancellationToken ct)
    {
        try
        {
            await _chat.RegistrarFeedbackAsync(clienteId, mensagemId, request.Util, ct);
            return NoContent();
        }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpGet("mensagens")]
    public async Task<ActionResult<IReadOnlyList<MensagemChatDto>>> Listar(int clienteId, CancellationToken ct) =>
        Ok(await _chat.ListarAsync(clienteId, ct: ct));
}
