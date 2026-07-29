using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.SignalR.Client;
using RabbitMQ.Client;
using FinancialChatRoom.Application.Chat.Dtos;
using FinancialChatRoom.IntegrationTests.Infrastructure;

namespace FinancialChatRoom.IntegrationTests.Stock;

/// <summary>
/// Integration tests for the stock quote command flow.
///
/// Unit tests verify the handler calls the publisher; these tests verify the full path:
/// - /stock= messages are routed to the correct queue (via spy)
/// - /stock= messages are NOT saved as chat messages
/// - A bot response published to stock-responses travels through
///   StockResponseConsumerService → DB persistence → SignalR broadcast to both connections
/// </summary>
public class StockCommandTests(IntegrationTestFixture fixture)
    : IntegrationTestBase(fixture), IClassFixture<IntegrationTestFixture>
{
    private async Task<(string Cookie, Guid RoomId)> SetupAsync(string suffix)
    {
        var userName = $"stock_{suffix}_{Guid.NewGuid():N}"[..30];
        using var client = Factory.CreateRawClient();
        await client.PostAsJsonAsync("/auth/register", new
        {
            UserName = userName, Email = $"{userName}@test.com", Password = "Pass@123"
        });
        var cookie = await Factory.LoginAsync(userName, "Pass@123");

        client.DefaultRequestHeaders.Add("Cookie", cookie);
        var rooms = await client.GetFromJsonAsync<List<RoomDto>>("/rooms");
        return (cookie, rooms!.First().Id);
    }

    [Fact]
    public async Task StockCommand_IsPublishedToCorrectQueue()
    {
        Factory.Publisher.Clear();
        var (cookie, roomId) = await SetupAsync("pub");

        await using var conn = Factory.CreateHubConnection(cookie);
        await conn.StartAsync();
        await conn.InvokeAsync("JoinRoom", roomId);

        await conn.InvokeAsync("SendMessage", roomId, "/stock=AAPL.US");

        // Give the hub a moment to process
        await Task.Delay(200);

        Factory.Publisher.Published.Should().ContainSingle(
            p => p.Queue == "stock-commands",
            "the hub must route /stock= to the stock-commands queue");
    }

    [Fact]
    public async Task StockCommand_PayloadContainsStockCode()
    {
        Factory.Publisher.Clear();
        var (cookie, roomId) = await SetupAsync("payload");

        await using var conn = Factory.CreateHubConnection(cookie);
        await conn.StartAsync();
        await conn.InvokeAsync("JoinRoom", roomId);

        await conn.InvokeAsync("SendMessage", roomId, "/stock=MSFT.US");
        await Task.Delay(200);

        var published = Factory.Publisher.Published.First(p => p.Queue == "stock-commands");
        var doc = JsonDocument.Parse(published.Json);

        doc.RootElement.GetProperty("StockCode").GetString()
            .Should().BeEquivalentTo("MSFT.US", because: "StockCode must be forwarded");
        doc.RootElement.GetProperty("RoomId").GetGuid()
            .Should().Be(roomId, because: "RoomId must be forwarded");
    }

    [Fact]
    public async Task StockCommand_IsNotSavedAsChatMessage()
    {
        Factory.Publisher.Clear();
        var (cookie, roomId) = await SetupAsync("nosave");

        await using var conn = Factory.CreateHubConnection(cookie);
        await conn.StartAsync();
        await conn.InvokeAsync("JoinRoom", roomId);

        await conn.InvokeAsync("SendMessage", roomId, "/stock=TSLA.US");
        await Task.Delay(200);

        using var client = Factory.CreateRawClient();
        client.DefaultRequestHeaders.Add("Cookie", cookie);
        var history = await client.GetFromJsonAsync<List<MessageDto>>($"/messages?roomId={roomId}");

        history.Should().NotContain(m => m.Content.Contains("/stock="),
            "raw /stock= commands must not be persisted");
    }

    [Theory]
    [InlineData("/test")]
    [InlineData("/stock")]
    [InlineData("/stock=")]
    public async Task InvalidSlashCommand_IsIgnoredAndNotSaved(string command)
    {
        Factory.Publisher.Clear();
        var (cookie, roomId) = await SetupAsync("invalidcmd");

        await using var conn = Factory.CreateHubConnection(cookie);
        await conn.StartAsync();
        await conn.InvokeAsync("JoinRoom", roomId);

        await conn.InvokeAsync("SendMessage", roomId, command);
        await Task.Delay(200);

        Factory.Publisher.Published.Should().BeEmpty("invalid slash commands must not be routed");

        using var client = Factory.CreateRawClient();
        client.DefaultRequestHeaders.Add("Cookie", cookie);
        var history = await client.GetFromJsonAsync<List<MessageDto>>($"/messages?roomId={roomId}");

        history.Should().NotContain(m => m.Content == command,
            "invalid slash commands must not be persisted");
    }

    [Fact]
    public async Task BotResponse_ArrivesOnAllRoomConnections()
    {
        var (aliceCookie, roomId) = await SetupAsync("botresp_a");
        var (bobCookie, _)        = await SetupAsync("botresp_b");

        // Trigger host startup and wait for StockResponseConsumerService to connect to RabbitMQ
        await Task.Delay(TimeSpan.FromSeconds(2));

        await using var aliceConn = Factory.CreateHubConnection(aliceCookie);
        await using var bobConn   = Factory.CreateHubConnection(bobCookie);
        await aliceConn.StartAsync();
        await bobConn.StartAsync();
        await aliceConn.InvokeAsync("JoinRoom", roomId);
        await bobConn.InvokeAsync("JoinRoom", roomId);

        var aliceReceived = new TaskCompletionSource<MessageDto>(TaskCreationOptions.RunContinuationsAsynchronously);
        var bobReceived   = new TaskCompletionSource<MessageDto>(TaskCreationOptions.RunContinuationsAsynchronously);
        aliceConn.On<MessageDto>("ReceiveMessage", msg => aliceReceived.TrySetResult(msg));
        bobConn.On<MessageDto>("ReceiveMessage",   msg => bobReceived.TrySetResult(msg));

        // Simulate the bot: publish a StockResponse directly to the stock-responses queue.
        // StockResponseConsumerService (running inside the test web host) will consume it,
        // save it to PostgreSQL as a bot message, then broadcast it via SignalR.
        await PublishBotResponseAsync(roomId, "AAPL.US quote is $195.50 per share");

        var aliceMsg = await aliceReceived.Task.WaitAsync(TimeSpan.FromSeconds(10));
        var bobMsg   = await bobReceived.Task.WaitAsync(TimeSpan.FromSeconds(10));

        aliceMsg.UserName.Should().Be("StockBot");
        aliceMsg.Content.Should().Contain("AAPL.US");
        bobMsg.Content.Should().Be(aliceMsg.Content);
    }

    /// <summary>
    /// Publishes a bot-style <c>{ RoomId, Message }</c> payload to the <c>stock-responses</c>
    /// queue in the Testcontainers RabbitMQ instance that the in-process API is connected to.
    /// </summary>
    private async Task PublishBotResponseAsync(Guid roomId, string message)
    {
        var connectionFactory = new ConnectionFactory
        {
            HostName = Fixture.QueueContainer.Hostname,
            Port     = Fixture.QueueContainer.GetMappedPublicPort(5672),
            UserName = "guest",
            Password = "guest",
        };

        await using var connection = await connectionFactory.CreateConnectionAsync();
        await using var channel    = await connection.CreateChannelAsync();

        await channel.QueueDeclareAsync(
            "stock-responses", durable: true, exclusive: false, autoDelete: false);

        var body  = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new { RoomId = roomId, Message = message }));
        var props = new BasicProperties { Persistent = true };

        await channel.BasicPublishAsync(
            exchange: "", routingKey: "stock-responses",
            mandatory: false, basicProperties: props, body: body);
    }

    private sealed record RoomDto(Guid Id, string Name);
}
