using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.SignalR.Client;
using FinancialChatRoom.Application.Chat.Dtos;
using FinancialChatRoom.IntegrationTests.Infrastructure;

namespace FinancialChatRoom.IntegrationTests.Chat;

/// <summary>
/// Integration tests that verify real-time messaging between two concurrent SignalR connections.
/// This is the class of tests that unit tests with mocks fundamentally cannot cover:
/// the full path from connection → hub → group broadcast → other connection.
/// </summary>
public class TwoConnectionsTests(IntegrationTestFixture fixture)
    : IntegrationTestBase(fixture), IClassFixture<IntegrationTestFixture>
{
    // ── Setup helpers ─────────────────────────────────────────────────────────

    private async Task<string> RegisterAndLoginAsync(string suffix)
    {
        var userName = $"conn_{suffix}_{Guid.NewGuid():N}"[..30];
        using var client = Factory.CreateRawClient();

        await client.PostAsJsonAsync("/auth/register", new
        {
            UserName = userName,
            Email = $"{userName}@test.com",
            Password = "Pass@123"
        });

        return await Factory.LoginAsync(userName, "Pass@123");
    }

    private async Task<Guid> GetGeneralRoomIdAsync(string cookie)
    {
        using var client = Factory.CreateRawClient();
        client.DefaultRequestHeaders.Add("Cookie", cookie);
        var rooms = await client.GetFromJsonAsync<List<RoomDto>>("/rooms");
        return rooms!.First().Id;
    }

    private async Task<HubConnection> ConnectAndJoinAsync(string cookie, Guid roomId)
    {
        var conn = Factory.CreateHubConnection(cookie);
        await conn.StartAsync();
        await conn.InvokeAsync("JoinRoom", roomId);
        return conn;
    }

    // ── Tests ─────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Alice_SendsMessage_Bob_ReceivesIt()
    {
        // Arrange: two users, same room
        var aliceCookie = await RegisterAndLoginAsync("alice");
        var bobCookie   = await RegisterAndLoginAsync("bob");
        var roomId      = await GetGeneralRoomIdAsync(aliceCookie);

        await using var aliceConn = await ConnectAndJoinAsync(aliceCookie, roomId);
        await using var bobConn   = await ConnectAndJoinAsync(bobCookie,   roomId);

        var received = new TaskCompletionSource<MessageDto>(TaskCreationOptions.RunContinuationsAsynchronously);
        bobConn.On<MessageDto>("ReceiveMessage", msg => received.TrySetResult(msg));

        // Act
        await aliceConn.InvokeAsync("SendMessage", roomId, "Hello from Alice!");

        // Assert: Bob receives the message within 5 s
        var bobMsg = await received.Task.WaitAsync(TimeSpan.FromSeconds(5));
        bobMsg.Content.Should().Be("Hello from Alice!");
        bobMsg.UserName.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task Bob_SendsMessage_Alice_ReceivesIt()
    {
        var aliceCookie = await RegisterAndLoginAsync("alice2");
        var bobCookie   = await RegisterAndLoginAsync("bob2");
        var roomId      = await GetGeneralRoomIdAsync(aliceCookie);

        await using var aliceConn = await ConnectAndJoinAsync(aliceCookie, roomId);
        await using var bobConn   = await ConnectAndJoinAsync(bobCookie,   roomId);

        var received = new TaskCompletionSource<MessageDto>(TaskCreationOptions.RunContinuationsAsynchronously);
        aliceConn.On<MessageDto>("ReceiveMessage", msg => received.TrySetResult(msg));

        await bobConn.InvokeAsync("SendMessage", roomId, "Hi from Bob!");

        var aliceMsg = await received.Task.WaitAsync(TimeSpan.FromSeconds(5));
        aliceMsg.Content.Should().Be("Hi from Bob!");
    }

    [Fact]
    public async Task SenderAlso_ReceivesOwnMessage_ViaGroupBroadcast()
    {
        var cookie = await RegisterAndLoginAsync("self");
        var roomId = await GetGeneralRoomIdAsync(cookie);

        await using var conn = await ConnectAndJoinAsync(cookie, roomId);

        var received = new TaskCompletionSource<MessageDto>(TaskCreationOptions.RunContinuationsAsynchronously);
        conn.On<MessageDto>("ReceiveMessage", msg => received.TrySetResult(msg));

        await conn.InvokeAsync("SendMessage", roomId, "Echo test");

        var msg = await received.Task.WaitAsync(TimeSpan.FromSeconds(5));
        msg.Content.Should().Be("Echo test");
    }

    [Fact]
    public async Task ConnectionOutsideRoom_DoesNotReceiveMessages()
    {
        var aliceCookie = await RegisterAndLoginAsync("alice3");
        var eveCookie   = await RegisterAndLoginAsync("eve");
        var roomId      = await GetGeneralRoomIdAsync(aliceCookie);

        await using var aliceConn = await ConnectAndJoinAsync(aliceCookie, roomId);

        // Eve connects but does NOT join the room
        await using var eveConn = Factory.CreateHubConnection(eveCookie);
        await eveConn.StartAsync();

        var eveReceived = false;
        eveConn.On<MessageDto>("ReceiveMessage", _ => eveReceived = true);

        await aliceConn.InvokeAsync("SendMessage", roomId, "Private to room");

        // Give a short window for any spurious delivery
        await Task.Delay(500);
        eveReceived.Should().BeFalse("Eve did not join the room");
    }

    [Fact]
    public async Task UnauthenticatedConnection_IsRejected()
    {
        // No cookie → hub requires [Authorize]
        var conn = Factory.CreateHubConnection(cookieHeader: "");
        var act = () => conn.StartAsync();
        await act.Should().ThrowAsync<HttpRequestException>();
    }

    [Fact]
    public async Task MessagesArePersisted_AndReturnedByHistoryEndpoint()
    {
        var aliceCookie = await RegisterAndLoginAsync("persist_alice");
        var bobCookie   = await RegisterAndLoginAsync("persist_bob");
        var roomId      = await GetGeneralRoomIdAsync(aliceCookie);

        await using var aliceConn = await ConnectAndJoinAsync(aliceCookie, roomId);
        await using var bobConn   = await ConnectAndJoinAsync(bobCookie,   roomId);

        var bobReceived = new TaskCompletionSource<MessageDto>(TaskCreationOptions.RunContinuationsAsynchronously);
        bobConn.On<MessageDto>("ReceiveMessage", msg => bobReceived.TrySetResult(msg));

        await aliceConn.InvokeAsync("SendMessage", roomId, "Persisted message");
        await bobReceived.Task.WaitAsync(TimeSpan.FromSeconds(5));

        // Verify message is in the history endpoint
        using var client = Factory.CreateRawClient();
        client.DefaultRequestHeaders.Add("Cookie", aliceCookie);
        var history = await client.GetFromJsonAsync<List<MessageDto>>($"/messages?roomId={roomId}");

        history.Should().Contain(m => m.Content == "Persisted message");
    }

    // ── DTOs used only for deserialization ───────────────────────────────────
    private sealed record RoomDto(Guid Id, string Name);
}
