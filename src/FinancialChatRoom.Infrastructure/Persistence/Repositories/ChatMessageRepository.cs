using Microsoft.EntityFrameworkCore;
using FinancialChatRoom.Domain.Entities;
using FinancialChatRoom.Domain.Interfaces;

namespace FinancialChatRoom.Infrastructure.Persistence.Repositories;

/// <summary>EF Core implementation of <see cref="IChatMessageRepository"/>.</summary>
public class ChatMessageRepository(ApplicationDbContext db) : IChatMessageRepository
{
    /// <inheritdoc/>
    public async Task<IEnumerable<ChatMessage>> GetLastMessagesAsync(Guid roomId, int count = 50, CancellationToken ct = default)
    {
        return await db.ChatMessages
            .Where(m => m.RoomId == roomId)
            .OrderByDescending(m => m.CreatedAt)
            .Take(count)
            .OrderBy(m => m.CreatedAt)
            .AsNoTracking()
            .ToListAsync(ct);
    }

    /// <inheritdoc/>
    public async Task AddAsync(ChatMessage message, CancellationToken ct = default)
    {
        db.ChatMessages.Add(message);
        await db.SaveChangesAsync(ct);
    }
}
