using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FinancialChatRoom.Application.Chat.Queries;

namespace FinancialChatRoom.Api.Controllers;

/// <summary>Provides access to chat message history.</summary>
[ApiController]
[Route("messages")]
[Authorize]
public class MessagesController(IMediator mediator) : ControllerBase
{
    /// <summary>Returns the last 50 messages for the specified room, ordered by timestamp.</summary>
    [HttpGet]
    public async Task<IActionResult> GetMessages([FromQuery] Guid roomId)
    {
        var messages = await mediator.Send(new GetMessagesQuery(roomId));
        return Ok(messages);
    }
}
