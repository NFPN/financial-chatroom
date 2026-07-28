using FinancialChatRoom.Domain.Entities;

namespace FinancialChatRoom.Domain.Interfaces;

/// <summary>Provides data access operations for chat messages.</summary>
public interface IChatMessageRepository
{
    /// <summary>Returns the last <paramref name="count"/> messages in the room, ordered ascending by timestamp.</summary>
    Task<IEnumerable<ChatMessage>> GetLastMessagesAsync(Guid roomId, int count = 50, CancellationToken ct = default);

    /// <summary>Persists a new message to the data store.</summary>
    Task AddAsync(ChatMessage message, CancellationToken ct = default);
}
