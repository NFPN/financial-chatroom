using FluentAssertions;
using FinancialChatRoom.Bot.Stooq;

namespace FinancialChatRoom.Tests.Stooq;

public class StooqClientParseTests
{
    // ── Stooq CSV ─────────────────────────────────────────────────────────────

    [Fact]
    public void ParseStooqClose_ValidCsv_ReturnsClosePrice()
    {
        const string csv = "Date,Open,High,Low,Close,Volume\r\n2024-01-15,185.59,188.44,185.16,186.19,53116065\r\n";
        StooqClient.ParseStooqClose(csv).Should().Be(186.19m);
    }

    [Fact]
    public void ParseStooqClose_MultipleDays_ReturnsMostRecentClose()
    {
        const string csv = "Date,Open,High,Low,Close,Volume\r\n2024-01-14,183.00,184.00,182.00,183.50,40000000\r\n2024-01-15,185.59,188.44,185.16,186.19,53116065\r\n";
        StooqClient.ParseStooqClose(csv).Should().Be(186.19m);
    }

    [Fact]
    public void ParseStooqClose_NdClose_ReturnsNull()
    {
        const string csv = "Date,Open,High,Low,Close,Volume\r\nN/D,N/D,N/D,N/D,N/D,0\r\n";
        StooqClient.ParseStooqClose(csv).Should().BeNull();
    }

    [Fact]
    public void ParseStooqClose_ZeroClose_ReturnsNull()
    {
        const string csv = "Date,Open,High,Low,Close,Volume\r\n2024-01-15,0,0,0,0,0\r\n";
        StooqClient.ParseStooqClose(csv).Should().BeNull();
    }

    [Fact]
    public void ParseStooqClose_Empty_ReturnsNull()
    {
        StooqClient.ParseStooqClose("").Should().BeNull();
    }

    [Fact]
    public void ParseStooqClose_OnlyHeader_ReturnsNull()
    {
        StooqClient.ParseStooqClose("Date,Open,High,Low,Close,Volume\r\n").Should().BeNull();
    }

    // ── Yahoo Finance JSON ─────────────────────────────────────────────────────

    [Fact]
    public void ParseYahooClose_ValidJson_ReturnsPrice()
    {
        const string json = """{"chart":{"result":[{"meta":{"regularMarketPrice":186.19}}],"error":null}}""";
        StooqClient.ParseYahooClose(json).Should().Be(186.19m);
    }

    [Fact]
    public void ParseYahooClose_ZeroPrice_ReturnsNull()
    {
        const string json = """{"chart":{"result":[{"meta":{"regularMarketPrice":0}}],"error":null}}""";
        StooqClient.ParseYahooClose(json).Should().BeNull();
    }

    [Fact]
    public void ParseYahooClose_EmptyResult_ReturnsNull()
    {
        const string json = """{"chart":{"result":[],"error":null}}""";
        StooqClient.ParseYahooClose(json).Should().BeNull();
    }

    [Fact]
    public void ParseYahooClose_InvalidJson_ReturnsNull()
    {
        StooqClient.ParseYahooClose("Access denied").Should().BeNull();
    }

    [Fact]
    public void ParseYahooClose_Empty_ReturnsNull()
    {
        StooqClient.ParseYahooClose("").Should().BeNull();
    }

    // ── Symbol conversion ─────────────────────────────────────────────────────

    [Theory]
    [InlineData("AAPL.US", "AAPL")]
    [InlineData("tsla.us", "TSLA")]
    [InlineData("BMW.DE", "BMW.DE")]
    [InlineData("AAPL", "AAPL")]
    public void ToYahooSymbol_StripsUsSuffixOnly(string input, string expected)
    {
        StooqClient.ToYahooSymbol(input).Should().Be(expected);
    }
}


