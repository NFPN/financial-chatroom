using MediatR;
using FinancialChatRoom.Application.Chat.Dtos;

namespace FinancialChatRoom.Application.Chat.Queries;

/// <summary>Query to retrieve the last 50 messages for a chat room.</summary>
public record GetMessagesQuery(Guid RoomId) : IRequest<IEnumerable<MessageDto>>;
