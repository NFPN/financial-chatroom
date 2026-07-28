namespace FinancialChatRoom.Bot.Models;

/// <summary>Represents a formatted stock quote response published to the <c>stock-responses</c> queue.</summary>
public class StockResponseMessage
{
    public Guid RoomId { get; set; }
    public string Message { get; set; } = string.Empty;
}
