using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;

namespace FinancialChatRoom.IntegrationTests.Infrastructure;

/// <summary>
/// Shared xUnit fixture that spins up real PostgreSQL and RabbitMQ containers once
/// for all tests in a class. Both containers are started in parallel and torn down
/// after all tests complete.
/// </summary>
public sealed class IntegrationTestFixture : IAsyncLifetime
{
    public PostgreSqlContainer DbContainer { get; } = new PostgreSqlBuilder("postgres:16-alpine")
        .WithDatabase("chatroom_tests")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    public RabbitMqContainer QueueContainer { get; } = new RabbitMqBuilder("rabbitmq:3-management-alpine")
        .WithUsername("guest")
        .WithPassword("guest")
        .Build();

    public Task InitializeAsync() =>
        Task.WhenAll(DbContainer.StartAsync(), QueueContainer.StartAsync());

    public Task DisposeAsync() =>
        Task.WhenAll(DbContainer.DisposeAsync().AsTask(), QueueContainer.DisposeAsync().AsTask());
}
