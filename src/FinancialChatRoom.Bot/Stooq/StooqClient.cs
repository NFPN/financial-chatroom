using System.Globalization;

namespace FinancialChatRoom.Bot.Stooq;

/// <summary>
/// HTTP client wrapper for the Stooq stock data API.
/// Fetches a CSV response and parses the closing price.
/// </summary>
public class StooqClient(HttpClient httpClient)
{
    // CSV format returned: Symbol,Date,Time,Open,High,Low,Close,Volume
    private const string UrlTemplate = "https://stooq.com/q/l/?s={0}&f=sd2t2ohlcv&h&e=csv";

    /// <summary>
    /// Returns the latest closing price for <paramref name="stockCode"/>,
    /// or <c>null</c> if the ticker is invalid, the market is closed, or parsing fails.
    /// </summary>
    public async Task<decimal?> GetCloseAsync(string stockCode, CancellationToken ct = default)
    {
        var url = string.Format(UrlTemplate, Uri.EscapeDataString(stockCode.ToLowerInvariant()));
        var csv = await httpClient.GetStringAsync(url, ct);
        return ParseClose(csv);
    }

    /// <summary>Parses the close price from a Stooq CSV response string.</summary>
    public static decimal? ParseClose(string csv)
    {
        var lines = csv.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length < 2) return null;

        var values = lines[1].Split(',');
        // Close is at column index 6
        if (values.Length < 7) return null;

        if (decimal.TryParse(values[6].Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var close)
            && close > 0)
            return close;

        return null;
    }
}
