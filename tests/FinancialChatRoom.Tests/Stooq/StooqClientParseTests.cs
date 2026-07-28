using FluentAssertions;
using FinancialChatRoom.Bot.Stooq;

namespace FinancialChatRoom.Tests.Stooq;

public class StooqClientParseTests
{
    // New Stooq daily endpoint format: Date,Open,High,Low,Close,Volume
    [Fact]
    public void ParseClose_ValidCsv_ReturnsClosePrice()
    {
        const string csv = "Date,Open,High,Low,Close,Volume\r\n2024-01-15,185.59,188.44,185.16,186.19,53116065\r\n";
        var result = StooqClient.ParseClose(csv);
        result.Should().Be(186.19m);
    }

    [Fact]
    public void ParseClose_MultipleDays_ReturnsMostRecentClose()
    {
        const string csv = "Date,Open,High,Low,Close,Volume\r\n2024-01-14,183.00,184.00,182.00,183.50,40000000\r\n2024-01-15,185.59,188.44,185.16,186.19,53116065\r\n";
        var result = StooqClient.ParseClose(csv);
        result.Should().Be(186.19m);
    }

    [Fact]
    public void ParseClose_NdClose_ReturnsNull()
    {
        const string csv = "Date,Open,High,Low,Close,Volume\r\nN/D,N/D,N/D,N/D,N/D,0\r\n";
        var result = StooqClient.ParseClose(csv);
        result.Should().BeNull();
    }

    [Fact]
    public void ParseClose_ZeroClose_ReturnsNull()
    {
        const string csv = "Date,Open,High,Low,Close,Volume\r\n2024-01-15,0,0,0,0,0\r\n";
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
        const string csv = "Date,Open,High,Low,Close,Volume\r\n";
        var result = StooqClient.ParseClose(csv);
        result.Should().BeNull();
    }
}
