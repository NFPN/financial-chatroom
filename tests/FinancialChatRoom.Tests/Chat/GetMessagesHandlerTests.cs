using FluentAssertions;
using NSubstitute;
using FinancialChatRoom.Application.Chat.Queries;
using FinancialChatRoom.Domain.Entities;
using FinancialChatRoom.Domain.Interfaces;

namespace FinancialChatRoom.Tests.Chat;

public class GetMessagesHandlerTests
{
    private readonly IChatMessageRepository _repository = Substitute.For<IChatMessageRepository>();
    private readonly GetMessagesHandler _handler;

    public GetMessagesHandlerTests()
    {
        _handler = new GetMessagesHandler(_repository);
    }

    [Fact]
    public async Task Handle_ReturnsMappedDtos()
    {
        var roomId = Guid.NewGuid();
        var messages = new[]
        {
            new ChatMessage { Id = Guid.NewGuid(), UserName = "alice", Content = "Hi", RoomId = roomId, CreatedAt = DateTime.UtcNow },
            new ChatMessage { Id = Guid.NewGuid(), UserName = "bob",   Content = "Hey", RoomId = roomId, CreatedAt = DateTime.UtcNow }
        };
        _repository.GetLastMessagesAsync(roomId, 50, Arg.Any<CancellationToken>()).Returns(messages);

        var result = (await _handler.Handle(new GetMessagesQuery(roomId), CancellationToken.None)).ToList();

        result.Should().HaveCount(2);
        result[0].UserName.Should().Be("alice");
        result[1].UserName.Should().Be("bob");
    }

    [Fact]
    public async Task Handle_EmptyRoom_ReturnsEmptyList()
    {
        var roomId = Guid.NewGuid();
        _repository.GetLastMessagesAsync(roomId, 50, Arg.Any<CancellationToken>()).Returns([]);

        var result = await _handler.Handle(new GetMessagesQuery(roomId), CancellationToken.None);

        result.Should().BeEmpty();
    }
}
