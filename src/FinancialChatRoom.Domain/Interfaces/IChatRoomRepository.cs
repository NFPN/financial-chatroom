using FinancialChatRoom.Domain.Entities;

namespace FinancialChatRoom.Domain.Interfaces;

/// <summary>Provides data access operations for chat rooms.</summary>
public interface IChatRoomRepository
{
    Task<IEnumerable<ChatRoom>> GetAllAsync(CancellationToken ct = default);
    Task<ChatRoom?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(ChatRoom room, CancellationToken ct = default);
}
