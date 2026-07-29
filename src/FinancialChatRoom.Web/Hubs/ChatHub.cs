using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using FinancialChatRoom.Application.Chat.Commands;
using FinancialChatRoom.Application.Stock.Commands;
using FinancialChatRoom.Web.Services;

namespace FinancialChatRoom.Web.Hubs;

/// <summary>
/// SignalR hub that handles real-time chat messaging.
/// Authenticated users can join rooms, send messages, and issue stock quote commands.
/// After saving a message, calls <see cref="ChatNotifier"/> so Blazor components update
/// without needing their own HubConnection.
/// </summary>
[Authorize]
public class ChatHub(IMediator mediator, ChatNotifier notifier) : Hub
{
    /// <summary>
    /// Sends a message to the specified room. If the content starts with <c>/stock=</c>,
    /// a stock quote is requested instead of saving the message.
    /// </summary>
    public async Task SendMessage(Guid roomId, string content)
    {
        var userName = Context.User?.Identity?.Name ?? "Anonymous";

        if (TryGetStockCode(content, out var stockCode))
        {
            await mediator.Send(new RequestStockQuoteCommand(roomId, userName, stockCode));
            return;
        }

        if (content.StartsWith('/'))
        {
            return;
        }

        var message = await mediator.Send(new SendMessageCommand(roomId, userName, content));

        // Notify Blazor components (no secondary WebSocket needed)
        await notifier.BroadcastAsync(roomId, message);

        // Also broadcast via SignalR groups for external / API-test clients
        await Clients.Group(roomId.ToString()).SendAsync("ReceiveMessage", message);
    }

    /// <summary>Subscribes the caller's connection to the given room group.</summary>
    public Task JoinRoom(Guid roomId) =>
        Groups.AddToGroupAsync(Context.ConnectionId, roomId.ToString());

    /// <summary>Removes the caller's connection from the given room group.</summary>
    public Task LeaveRoom(Guid roomId) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, roomId.ToString());

    private static bool TryGetStockCode(string content, out string stockCode)
    {
        stockCode = string.Empty;
        if (!content.StartsWith("/stock=", StringComparison.OrdinalIgnoreCase))
            return false;

        stockCode = content[7..].Trim();
        return !string.IsNullOrWhiteSpace(stockCode);
    }
}
