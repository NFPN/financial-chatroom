using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;

namespace FinancialChatRoom.Bot.Stooq;

/// <summary>
/// Fetches stock closing prices from Stooq, falling back to Yahoo Finance if Stooq is unavailable.
/// </summary>
public partial class StooqClient(ILogger<StooqClient> logger)
{
    private const string StooqBase = "https://stooq.com";
    private const string StooqCsvTemplate = "/q/d/l/?s={0}&i=d";

    private const string YahooBase = "https://query1.finance.yahoo.com";
    private const string YahooApiTemplate = "/v8/finance/chart/{0}?interval=1d&range=1d";

    private static readonly CookieContainer _cookies = new();
    private static readonly HttpClient _stooqHttp = new(
        new HttpClientHandler { CookieContainer = _cookies, UseCookies = true })
    {
        BaseAddress = new Uri(StooqBase),
        Timeout = TimeSpan.FromSeconds(20),
        DefaultRequestHeaders = { { "User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36" } }
    };

    private static readonly HttpClient _yahooHttp = new()
    {
        BaseAddress = new Uri(YahooBase),
        Timeout = TimeSpan.FromSeconds(20),
        DefaultRequestHeaders = { { "User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36" } }
    };

    /// <summary>
    /// Returns the latest closing price for <paramref name="stockCode"/>,
    /// trying Stooq first and falling back to Yahoo Finance on failure.
    /// </summary>
    public async Task<decimal?> GetCloseAsync(string stockCode, CancellationToken ct = default)
    {
        var close = await TryStooqAsync(stockCode, ct);
        if (close is not null)
            return close;

        logger.LogWarning("Stooq failed for {StockCode}, trying Yahoo Finance fallback...", stockCode);
        return await TryYahooAsync(stockCode, ct);
    }

    private async Task<decimal?> TryStooqAsync(string stockCode, CancellationToken ct)
    {
        try
        {
            var path = string.Format(StooqCsvTemplate, Uri.EscapeDataString(stockCode.ToLowerInvariant()));
            var body = await _stooqHttp.GetStringAsync(path, ct);

            if (body.Contains("__verify"))
            {
                logger.LogInformation("Stooq PoW challenge detected for {StockCode}, solving...", stockCode);
                body = await SolvePoWAndRetryAsync(path, body, stockCode, ct);
            }

            var close = ParseStooqClose(body);
            if (close is not null)
                logger.LogInformation("Stooq close={Close} for {StockCode}", close, stockCode);
            else
                logger.LogWarning("Stooq returned no usable data for {StockCode}. Snippet: {Snippet}",
                    stockCode, body.Length > 120 ? body[..120] : body);

            return close;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Stooq request failed for {StockCode}", stockCode);
            return null;
        }
    }

    private async Task<decimal?> TryYahooAsync(string stockCode, CancellationToken ct)
    {
        try
        {
            var symbol = ToYahooSymbol(stockCode);
            var path = string.Format(YahooApiTemplate, Uri.EscapeDataString(symbol));
            var json = await _yahooHttp.GetStringAsync(path, ct);

            var close = ParseYahooClose(json);
            if (close is not null)
                logger.LogInformation("Yahoo Finance close={Close} for {StockCode}", close, stockCode);
            else
                logger.LogWarning("Yahoo Finance returned no usable data for {StockCode}", stockCode);

            return close;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Yahoo Finance request failed for {StockCode}", stockCode);
            return null;
        }
    }

    private async Task<string> SolvePoWAndRetryAsync(string path, string html, string stockCode, CancellationToken ct)
    {
        var m = ChallengeRegex().Match(html);
        if (!m.Success)
        {
            logger.LogError("PoW regex did not match for {StockCode}. Snippet: {Snippet}",
                stockCode, html.Length > 300 ? html[..300] : html);
            return string.Empty;
        }

        var challenge = m.Groups[1].Value;
        var difficulty = int.Parse(m.Groups[2].Value);
        var prefix = new string('0', difficulty);

        long n = 0;
        while (true)
        {
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes(challenge + n));
            if (Convert.ToHexString(hash).StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                break;
            n++;
            ct.ThrowIfCancellationRequested();
        }
        logger.LogDebug("PoW solved: n={Nonce}", n);

        var verifyResponse = await _stooqHttp.PostAsync("/__verify",
            new FormUrlEncodedContent([new("c", challenge), new("n", n.ToString())]), ct);
        logger.LogInformation("/__verify response: {StatusCode}", verifyResponse.StatusCode);

        return await _stooqHttp.GetStringAsync(path, ct);
    }

    // ── Parsers ───────────────────────────────────────────────────────────────

    /// <summary>Parses the close price from a Stooq daily CSV (Date,Open,High,Low,Close,Volume).</summary>
    public static decimal? ParseStooqClose(string csv)
    {
        var lines = csv.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length < 2) return null;

        var values = lines[^1].Split(',');
        if (values.Length < 5) return null;

        if (decimal.TryParse(values[4].Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var close)
            && close > 0)
            return close;

        return null;
    }

    /// <summary>Parses the regular market price from a Yahoo Finance chart API JSON response.</summary>
    public static decimal? ParseYahooClose(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (!root.TryGetProperty("chart", out var chart)) return null;
            if (!chart.TryGetProperty("result", out var result)) return null;
            if (result.ValueKind != JsonValueKind.Array || result.GetArrayLength() == 0) return null;

            var meta = result[0].GetProperty("meta");
            if (!meta.TryGetProperty("regularMarketPrice", out var price)) return null;

            var close = price.GetDecimal();
            return close > 0 ? close : null;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>Strips the ".US" country suffix Stooq uses; Yahoo Finance expects bare US symbols.</summary>
    public static string ToYahooSymbol(string stockCode)
    {
        var upper = stockCode.ToUpperInvariant();
        return upper.EndsWith(".US") ? upper[..^3] : upper;
    }

    [GeneratedRegex(@"const c=""([^""]+)"",d=(\d+)")]
    private static partial Regex ChallengeRegex();
}

