namespace FinancialChatRoom.Domain.Entities;

/// <summary>Represents a chat room where users can exchange messages.</summary>
public class ChatRoom
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Display name of the chat room.</summary>
    public string Name { get; set; } = string.Empty;

    public ICollection<ChatMessage> Messages { get; set; } = [];
}
