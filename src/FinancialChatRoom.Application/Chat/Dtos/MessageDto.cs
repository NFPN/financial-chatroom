namespace FinancialChatRoom.Application.Chat.Dtos;

/// <summary>Lightweight representation of a chat message returned to clients.</summary>
public record MessageDto(Guid Id, string UserName, string Content, DateTime CreatedAt, Guid RoomId);
