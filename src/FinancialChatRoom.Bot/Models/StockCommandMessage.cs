namespace FinancialChatRoom.Bot.Models;

/// <summary>Represents a stock quote request consumed from the <c>stock-commands</c> queue.</summary>
public class StockCommandMessage
{
    public Guid RoomId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string StockCode { get; set; } = string.Empty;
}
