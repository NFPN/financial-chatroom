using MediatR;

namespace FinancialChatRoom.Application.Stock.Commands;

/// <summary>Command to request a stock quote by publishing a stock command to the message broker.</summary>
public record RequestStockQuoteCommand(Guid RoomId, string UserName, string StockCode) : IRequest;
