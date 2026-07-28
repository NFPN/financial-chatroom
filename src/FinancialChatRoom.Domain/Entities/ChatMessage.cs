namespace FinancialChatRoom.Domain.Entities;

/// <summary>A single message posted in a chat room.</summary>
public class ChatMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Text content of the message.</summary>
    public string Content { get; set; } = string.Empty;

    /// <summary>Name of the user or bot that sent the message.</summary>
    public string UserName { get; set; } = string.Empty;

    public Guid RoomId { get; set; }
    public ChatRoom Room { get; set; } = null!;

    /// <summary>UTC timestamp when the message was created.</summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
