using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using FinancialChatRoom.Domain.Interfaces;

namespace FinancialChatRoom.IntegrationTests.Infrastructure;

/// <summary>
/// Custom <see cref="WebApplicationFactory{TEntryPoint}"/> that wires the running application
/// to real test containers (PostgreSQL + RabbitMQ) instead of production infrastructure.
/// <list type="bullet">
///   <item>Connection strings are overridden via in-memory configuration (same Npgsql provider — no dual-provider issue).</item>
///   <item><see cref="IRabbitMqPublisher"/> is replaced with <see cref="SpyRabbitMqPublisher"/> for command-routing assertions.</item>
///   <item><c>StockResponseConsumerService</c> is <b>kept alive</b>: it connects to the real RabbitMQ container,
///   enabling end-to-end tests of the consumer → SignalR broadcast path.</item>
/// </list>
/// </summary>
public sealed class ChatRoomWebApplicationFactory(IntegrationTestFixture fixture)
    : WebApplicationFactory<Program>
{
    public SpyRabbitMqPublisher Publisher { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Override connection strings — added last so they take precedence over appsettings.json.
        // The EF Core lambda in AddInfrastructure captures IConfiguration lazily, so the
        // in-memory values are resolved when the first DbContext is created.
        builder.ConfigureAppConfiguration((_, config) =>
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = fixture.DbContainer.GetConnectionString(),
                ["RabbitMQ:Host"]     = fixture.QueueContainer.Hostname,
                ["RabbitMQ:Port"]     = fixture.QueueContainer.GetMappedPublicPort(5672).ToString(),
                ["RabbitMQ:Username"] = "guest",
                ["RabbitMQ:Password"] = "guest",
            }));

        builder.ConfigureServices(services =>
        {
            // Swap the real publisher for the in-memory spy so tests can assert on what
            // was routed to which queue without needing a real AMQP consumer.
            // StockResponseConsumerService reads from a DIFFERENT queue (stock-responses)
            // and still connects to the real RabbitMQ container via the overridden config.
            services.RemoveAll<IRabbitMqPublisher>();
            services.AddSingleton<IRabbitMqPublisher>(Publisher);
        });
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Creates an <see cref="HttpClient"/> that does NOT handle cookies automatically
    /// so raw <c>Set-Cookie</c> response headers are visible to tests.
    /// </summary>
    public HttpClient CreateRawClient() =>
        CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

    /// <summary>
    /// Logs in <paramref name="userName"/> (registers first if not yet created via a separate client)
    /// and returns the raw <c>name=value</c> cookie string for use in SignalR connection headers.
    /// </summary>
    public async Task<string> LoginAsync(string userName, string password)
    {
        using var client = CreateRawClient();
        var response = await client.PostAsJsonAsync("/auth/login",
            new { UserName = userName, Password = password });
        response.EnsureSuccessStatusCode();

        if (!response.Headers.TryGetValues("Set-Cookie", out var setCookies))
            throw new InvalidOperationException($"No Set-Cookie header returned for '{userName}'.");

        return string.Join("; ", setCookies.Select(h => h.Split(';')[0]));
    }

    /// <summary>
    /// Builds a <see cref="HubConnection"/> routed through the in-process test server,
    /// authenticated using the supplied cookie string.
    /// </summary>
    public HubConnection CreateHubConnection(string cookieHeader) =>
        new HubConnectionBuilder()
            .WithUrl(new Uri(Server.BaseAddress, "chatHub"), opts =>
            {
                opts.HttpMessageHandlerFactory = _ => Server.CreateHandler();
                // Only add the Cookie header when it has a value — an empty string is an
                // invalid header value and causes a FormatException before the request is sent.
                if (!string.IsNullOrEmpty(cookieHeader))
                    opts.Headers.Add("Cookie", cookieHeader);
            })
            .Build();
}

