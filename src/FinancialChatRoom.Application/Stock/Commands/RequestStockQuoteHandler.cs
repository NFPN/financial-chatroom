using MediatR;
using FinancialChatRoom.Domain.Interfaces;

namespace FinancialChatRoom.Application.Stock.Commands;

/// <summary>Handles <see cref="RequestStockQuoteCommand"/> by publishing to the stock-commands queue.</summary>
public class RequestStockQuoteHandler(IRabbitMqPublisher publisher) : IRequestHandler<RequestStockQuoteCommand>
{
    public async Task Handle(RequestStockQuoteCommand request, CancellationToken cancellationToken)
    {
        await publisher.PublishAsync("stock-commands", new
        {
            request.RoomId,
            request.UserName,
            request.StockCode
        }, cancellationToken);
    }
}
