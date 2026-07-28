using FluentAssertions;
using NSubstitute;
using FinancialChatRoom.Application.Chat.Commands;
using FinancialChatRoom.Domain.Entities;
using FinancialChatRoom.Domain.Interfaces;

namespace FinancialChatRoom.Tests.Chat;

public class SendMessageHandlerTests
{
    private readonly IChatMessageRepository _repository = Substitute.For<IChatMessageRepository>();
    private readonly SendMessageHandler _handler;

    public SendMessageHandlerTests()
    {
        _handler = new SendMessageHandler(_repository);
    }

    [Fact]
    public async Task Handle_ValidCommand_CallsRepositoryAndReturnsDto()
    {
        var roomId = Guid.NewGuid();
        var command = new SendMessageCommand(roomId, "alice", "Hello!");

        var result = await _handler.Handle(command, CancellationToken.None);

        result.UserName.Should().Be("alice");
        result.Content.Should().Be("Hello!");
        result.RoomId.Should().Be(roomId);
        result.Id.Should().NotBeEmpty();
        await _repository.Received(1).AddAsync(Arg.Is<ChatMessage>(m =>
            m != null && m.UserName == "alice" && m.Content == "Hello!" && m.RoomId == roomId),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_SetsCreatedAtToUtcNow()
    {
        var command = new SendMessageCommand(Guid.NewGuid(), "bob", "Test");
        var before = DateTime.UtcNow;

        var result = await _handler.Handle(command, CancellationToken.None);

        result.CreatedAt.Should().BeOnOrAfter(before).And.BeOnOrBefore(DateTime.UtcNow);
    }
}
