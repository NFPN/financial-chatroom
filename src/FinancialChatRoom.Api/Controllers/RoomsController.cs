using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FinancialChatRoom.Domain.Interfaces;

namespace FinancialChatRoom.Api.Controllers;

/// <summary>Provides access to available chat rooms.</summary>
[ApiController]
[Route("rooms")]
[Authorize]
public class RoomsController(IChatRoomRepository roomRepository) : ControllerBase
{
    /// <summary>Returns all chat rooms.</summary>
    [HttpGet]
    public async Task<IActionResult> GetRooms()
    {
        var rooms = await roomRepository.GetAllAsync();
        return Ok(rooms.Select(r => new { r.Id, r.Name }));
    }
}
