using NSubstitute;
using FinancialChatRoom.Application.Stock.Commands;
using FinancialChatRoom.Domain.Interfaces;

namespace FinancialChatRoom.Tests.Stock;

public class RequestStockQuoteHandlerTests
{
    private readonly IRabbitMqPublisher _publisher = Substitute.For<IRabbitMqPublisher>();
    private readonly RequestStockQuoteHandler _handler;

    public RequestStockQuoteHandlerTests()
    {
        _handler = new RequestStockQuoteHandler(_publisher);
    }

    [Fact]
    public async Task Handle_PublishesToStockCommandsQueue()
    {
        var command = new RequestStockQuoteCommand(Guid.NewGuid(), "alice", "AAPL.US");

        await _handler.Handle(command, CancellationToken.None);

        await _publisher.Received(1).PublishAsync(
            "stock-commands",
            Arg.Any<object>(),
            Arg.Any<CancellationToken>());
    }
}
