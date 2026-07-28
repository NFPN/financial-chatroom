using System.Collections.Concurrent;
using System.Text.Json;
using FinancialChatRoom.Domain.Interfaces;

namespace FinancialChatRoom.IntegrationTests.Infrastructure;

/// <summary>
/// In-memory spy for <see cref="IRabbitMqPublisher"/>.
/// Records every publish call so tests can assert on it.
/// </summary>
public sealed class SpyRabbitMqPublisher : IRabbitMqPublisher
{
    private readonly ConcurrentBag<(string Queue, string Json)> _published = [];

    public IReadOnlyCollection<(string Queue, string Json)> Published => _published;

    public Task PublishAsync<T>(string queue, T message, CancellationToken ct = default)
    {
        _published.Add((queue, JsonSerializer.Serialize(message)));
        return Task.CompletedTask;
    }

    public void Clear() => _published.Clear();
}
