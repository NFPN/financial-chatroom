using Microsoft.EntityFrameworkCore;
using FinancialChatRoom.Domain.Entities;
using FinancialChatRoom.Domain.Interfaces;

namespace FinancialChatRoom.Infrastructure.Persistence.Repositories;

/// <summary>EF Core implementation of <see cref="IChatRoomRepository"/>.</summary>
public class ChatRoomRepository(ApplicationDbContext db) : IChatRoomRepository
{
    /// <inheritdoc/>
    public async Task<IEnumerable<ChatRoom>> GetAllAsync(CancellationToken ct = default)
        => await db.ChatRooms.AsNoTracking().ToListAsync(ct);

    /// <inheritdoc/>
    public async Task<ChatRoom?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await db.ChatRooms.FindAsync([id], ct);

    /// <inheritdoc/>
    public async Task AddAsync(ChatRoom room, CancellationToken ct = default)
    {
        db.ChatRooms.Add(room);
        await db.SaveChangesAsync(ct);
    }
}
