using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace FinancialChatRoom.Bot.Stooq;

/// <summary>
/// HTTP client wrapper for the Stooq stock data API.
/// Uses the daily CSV endpoint and solves the site's SHA-256 proof-of-work
/// challenge automatically when encountered.
/// </summary>
public partial class StooqClient
{
    private const string BaseUrl = "https://stooq.com";
    private const string PathTemplate = "/q/d/l/?s={0}&i=d";

    // Single shared client with persistent cookie container so the PoW
    // verification cookie is reused across calls (avoids re-solving every time).
    private static readonly CookieContainer _cookies = new();
    private static readonly HttpClient _http = new(
        new HttpClientHandler { CookieContainer = _cookies, UseCookies = true })
    {
        BaseAddress = new Uri(BaseUrl),
        DefaultRequestHeaders = { { "User-Agent", "Mozilla/5.0 (compatible; StockBot/1.0)" } }
    };

    /// <summary>
    /// Returns the latest closing price for <paramref name="stockCode"/>,
    /// or <c>null</c> if the ticker is invalid or parsing fails.
    /// </summary>
    public async Task<decimal?> GetCloseAsync(string stockCode, CancellationToken ct = default)
    {
        var path = string.Format(PathTemplate, Uri.EscapeDataString(stockCode.ToLowerInvariant()));

        var body = await _http.GetStringAsync(path, ct);

        // Stooq may return a PoW challenge page — detect and solve it once.
        if (body.Contains("__verify"))
            body = await SolvePoWAndRetryAsync(path, body, ct);

        return ParseClose(body);
    }

    private static async Task<string> SolvePoWAndRetryAsync(string path, string html, CancellationToken ct)
    {
        // Extract: const c="<challenge>",d=<difficulty>
        var m = ChallengeRegex().Match(html);
        if (!m.Success) return string.Empty;

        var challenge = m.Groups[1].Value;
        var difficulty = int.Parse(m.Groups[2].Value);
        var prefix = new string('0', difficulty);

        // Find n such that hex(SHA256(challenge + n)) starts with <difficulty> zeros.
        long n = 0;
        while (true)
        {
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes(challenge + n));
            if (Convert.ToHexString(hash).StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                break;
            n++;
            ct.ThrowIfCancellationRequested();
        }

        // Submit proof — server sets a session cookie on success.
        await _http.PostAsync("/__verify",
            new FormUrlEncodedContent([new("c", challenge), new("n", n.ToString())]), ct);

        // Retry the original request now that we hold the verification cookie.
        return await _http.GetStringAsync(path, ct);
    }

    /// <summary>Parses the close price from a Stooq daily CSV response.</summary>
    /// <remarks>Format: Date,Open,High,Low,Close,Volume — take the last data row.</remarks>
    public static decimal? ParseClose(string csv)
    {
        var lines = csv.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length < 2) return null;

        // Last row = most recent trading day.
        var values = lines[^1].Split(',');
        if (values.Length < 5) return null;

        if (decimal.TryParse(values[4].Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var close)
            && close > 0)
            return close;

        return null;
    }

    [GeneratedRegex(@"const c=""([^""]+)"",d=(\d+)")]
    private static partial Regex ChallengeRegex();
}
