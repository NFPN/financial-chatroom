using MediatR;
using FinancialChatRoom.Application.Chat.Dtos;

namespace FinancialChatRoom.Application.Chat.Commands;

/// <summary>Command to save a new chat message and return its DTO.</summary>
public record SendMessageCommand(Guid RoomId, string UserName, string Content) : IRequest<MessageDto>;
