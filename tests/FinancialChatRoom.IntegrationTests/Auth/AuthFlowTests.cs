using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using FinancialChatRoom.IntegrationTests.Infrastructure;

namespace FinancialChatRoom.IntegrationTests.Auth;

/// <summary>
/// Integration tests for the authentication flow.
/// Verifies register → login → /auth/me and protection of secured endpoints.
/// </summary>
public class AuthFlowTests(IntegrationTestFixture fixture)
    : IntegrationTestBase(fixture), IClassFixture<IntegrationTestFixture>
{
    [Fact]
    public async Task Register_WithValidData_Returns200()
    {
        using var client = Factory.CreateRawClient();

        var response = await client.PostAsJsonAsync("/auth/register", new
        {
            UserName = $"user_{Guid.NewGuid():N}",
            Email = "test@example.com",
            Password = "Pass@123"
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<Dictionary<string, string>>();
        body!["message"].Should().Be("User registered successfully.");
    }

    [Fact]
    public async Task Register_DuplicateUserName_Returns400()
    {
        using var client = Factory.CreateRawClient();
        var userName = $"dup_{Guid.NewGuid():N}";

        await client.PostAsJsonAsync("/auth/register", new
        {
            UserName = userName, Email = "a@b.com", Password = "Pass@123"
        });

        // Second registration with same name
        var second = await client.PostAsJsonAsync("/auth/register", new
        {
            UserName = userName, Email = "c@d.com", Password = "Pass@123"
        });

        second.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Login_WithValidCredentials_ReturnsCookieAnd200()
    {
        var userName = $"user_{Guid.NewGuid():N}";
        using var client = Factory.CreateRawClient();

        await client.PostAsJsonAsync("/auth/register", new
        {
            UserName = userName, Email = "x@y.com", Password = "Pass@123"
        });

        var loginResp = await client.PostAsJsonAsync("/auth/login", new
        {
            UserName = userName, Password = "Pass@123"
        });

        loginResp.StatusCode.Should().Be(HttpStatusCode.OK);
        loginResp.Headers.Should().ContainKey("Set-Cookie");
    }

    [Fact]
    public async Task Login_WithWrongPassword_Returns401()
    {
        var userName = $"user_{Guid.NewGuid():N}";
        using var client = Factory.CreateRawClient();

        await client.PostAsJsonAsync("/auth/register", new
        {
            UserName = userName, Email = "a@b.com", Password = "Pass@123"
        });

        var resp = await client.PostAsJsonAsync("/auth/login", new
        {
            UserName = userName, Password = "WrongPassword!"
        });

        resp.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Me_WithValidSession_ReturnsUserName()
    {
        var userName = $"me_{Guid.NewGuid():N}";

        using var rawClient = Factory.CreateRawClient();
        await rawClient.PostAsJsonAsync("/auth/register", new
        {
            UserName = userName, Email = $"{userName}@test.com", Password = "Pass@123"
        });

        var cookie = await Factory.LoginAsync(userName, "Pass@123");

        using var authClient = Factory.CreateRawClient();
        authClient.DefaultRequestHeaders.Add("Cookie", cookie);

        var resp = await authClient.GetAsync("/auth/me");
        resp.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await resp.Content.ReadFromJsonAsync<Dictionary<string, string>>();
        body!["userName"].Should().Be(userName);
    }

    [Fact]
    public async Task ProtectedEndpoints_WithoutAuth_Return401()
    {
        using var client = Factory.CreateRawClient();

        var resp = await client.GetAsync("/rooms");
        resp.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        resp = await client.GetAsync("/messages?roomId=" + Guid.NewGuid());
        resp.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
