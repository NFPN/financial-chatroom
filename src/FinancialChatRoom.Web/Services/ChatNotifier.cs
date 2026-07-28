using System.Collections.Concurrent;
using FinancialChatRoom.Application.Chat.Dtos;

namespace FinancialChatRoom.Web.Services;

/// <summary>
/// Singleton service that bridges <see cref="Hubs.ChatHub"/> and
/// <see cref="BackgroundServices.StockResponseConsumerService"/> to live Blazor components.
/// Avoids opening a secondary SignalR HubConnection from components back to the hub.
/// </summary>
public sealed class ChatNotifier
{
    private readonly ConcurrentDictionary<Guid, List<Func<MessageDto, Task>>> _subscribers = new();

    /// <summary>Subscribes <paramref name="callback"/> to messages posted in <paramref name="roomId"/>.</summary>
    public void Subscribe(Guid roomId, Func<MessageDto, Task> callback)
    {
        _subscribers.GetOrAdd(roomId, _ => []).Add(callback);
    }

    /// <summary>Removes a previously registered callback for <paramref name="roomId"/>.</summary>
    public void Unsubscribe(Guid roomId, Func<MessageDto, Task> callback)
    {
        if (_subscribers.TryGetValue(roomId, out var list))
        {
            lock (list)
                list.Remove(callback);
        }
    }

    /// <summary>Invokes all callbacks registered for <paramref name="roomId"/> with the given message.</summary>
    public async Task BroadcastAsync(Guid roomId, MessageDto message)
    {
        if (!_subscribers.TryGetValue(roomId, out var list)) return;

        Func<MessageDto, Task>[] snapshot;
        lock (list)
            snapshot = [.. list];

        foreach (var cb in snapshot)
        {
            try { await cb(message); }
            catch { /* component may have been disposed — ignore */ }
        }
    }
}
