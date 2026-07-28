using MediatR;
using FinancialChatRoom.Application.Chat.Dtos;
using FinancialChatRoom.Domain.Interfaces;

namespace FinancialChatRoom.Application.Chat.Queries;

/// <summary>Handles <see cref="GetMessagesQuery"/> by returning the last 50 messages in a room.</summary>
public class GetMessagesHandler(IChatMessageRepository repository) : IRequestHandler<GetMessagesQuery, IEnumerable<MessageDto>>
{
    public async Task<IEnumerable<MessageDto>> Handle(GetMessagesQuery request, CancellationToken cancellationToken)
    {
        var messages = await repository.GetLastMessagesAsync(request.RoomId, 50, cancellationToken);
        return messages.Select(m => new MessageDto(m.Id, m.UserName, m.Content, m.CreatedAt, m.RoomId));
    }
}
