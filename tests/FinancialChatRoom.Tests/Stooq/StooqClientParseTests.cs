using FluentAssertions;
using FinancialChatRoom.Bot.Stooq;

namespace FinancialChatRoom.Tests.Stooq;

public class StooqClientParseTests
{
    [Fact]
    public void ParseClose_ValidCsv_ReturnsClosePrice()
    {
        const string csv = "Symbol,Date,Time,Open,High,Low,Close,Volume\r\nAAPL.US,2024-01-15,16:00:00,185.59,188.44,185.16,186.19,53116065\r\n";
        var result = StooqClient.ParseClose(csv);
        result.Should().Be(186.19m);
    }

    [Fact]
    public void ParseClose_NdClose_ReturnsNull()
    {
        const string csv = "Symbol,Date,Time,Open,High,Low,Close,Volume\r\nINVALID,N/D,,N/D,N/D,N/D,N/D,0\r\n";
        var result = StooqClient.ParseClose(csv);
        result.Should().BeNull();
    }

    [Fact]
    public void ParseClose_ZeroClose_ReturnsNull()
    {
        const string csv = "Symbol,Date,Time,Open,High,Low,Close,Volume\r\nXXX,2024-01-15,16:00:00,0,0,0,0,0\r\n";
        var result = StooqClient.ParseClose(csv);
        result.Should().BeNull();
    }

    [Fact]
    public void ParseClose_EmptyCsv_ReturnsNull()
    {
        var result = StooqClient.ParseClose("");
        result.Should().BeNull();
    }

    [Fact]
    public void ParseClose_OnlyHeader_ReturnsNull()
    {
        const string csv = "Symbol,Date,Time,Open,High,Low,Close,Volume\r\n";
        var result = StooqClient.ParseClose(csv);
        result.Should().BeNull();
    }
}
