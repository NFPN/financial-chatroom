using MediatR;
using FinancialChatRoom.Application.Chat.Dtos;
using FinancialChatRoom.Domain.Entities;
using FinancialChatRoom.Domain.Interfaces;

namespace FinancialChatRoom.Application.Chat.Commands;

/// <summary>Handles <see cref="SendMessageCommand"/> by persisting the message and returning its DTO.</summary>
public class SendMessageHandler(IChatMessageRepository repository) : IRequestHandler<SendMessageCommand, MessageDto>
{
    public async Task<MessageDto> Handle(SendMessageCommand request, CancellationToken cancellationToken)
    {
        var message = new ChatMessage
        {
            Content = request.Content,
            UserName = request.UserName,
            RoomId = request.RoomId
        };

        await repository.AddAsync(message, cancellationToken);
        return new MessageDto(message.Id, message.UserName, message.Content, message.CreatedAt, message.RoomId);
    }
}
