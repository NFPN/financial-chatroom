namespace FinancialChatRoom.Infrastructure.Messaging;

/// <summary>Message types used by the in-memory stock bus (local/installer mode).</summary>
public sealed record InMemoryStockCommand(Guid RoomId, string UserName, string StockCode);
public sealed record InMemoryStockResponse(Guid RoomId, string Message);
