namespace FinancialChatRoom.IntegrationTests.Infrastructure;

/// <summary>
/// Base class for all integration test classes.
/// Creates a <see cref="ChatRoomWebApplicationFactory"/> from the shared
/// <see cref="IntegrationTestFixture"/> and disposes it after the test class finishes.
/// </summary>
public abstract class IntegrationTestBase : IAsyncLifetime
{
    protected readonly ChatRoomWebApplicationFactory Factory;
    protected readonly IntegrationTestFixture Fixture;

    protected IntegrationTestBase(IntegrationTestFixture fixture)
    {
        Fixture = fixture;
        Factory = new ChatRoomWebApplicationFactory(fixture);
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync()
    {
        Factory.Dispose();
        return Task.CompletedTask;
    }
}
