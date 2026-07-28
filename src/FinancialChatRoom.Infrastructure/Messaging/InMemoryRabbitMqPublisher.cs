using System.Text.Json;
using FinancialChatRoom.Domain.Interfaces;

namespace FinancialChatRoom.Infrastructure.Messaging;

/// <summary>
/// In-memory implementation of <see cref="IRabbitMqPublisher"/> for local / installer mode.
/// Routes "stock-commands" and "stock-responses" to <see cref="InMemoryStockBus"/> channels.
/// All other queue names are silently ignored (no-op).
/// </summary>
public sealed class InMemoryRabbitMqPublisher(InMemoryStockBus bus) : IRabbitMqPublisher
{
    private static readonly JsonSerializerOptions JsonOptions =
        new() { PropertyNameCaseInsensitive = true };

    public async Task PublishAsync<T>(string queue, T message, CancellationToken ct = default)
    {
        var json = JsonSerializer.Serialize(message);

        switch (queue)
        {
            case "stock-commands":
                var cmd = JsonSerializer.Deserialize<InMemoryStockCommand>(json, JsonOptions)
                    ?? throw new InvalidOperationException("Failed to deserialize stock command.");
                await bus.CommandWriter.WriteAsync(cmd, ct);
                break;

            case "stock-responses":
                var resp = JsonSerializer.Deserialize<InMemoryStockResponse>(json, JsonOptions)
                    ?? throw new InvalidOperationException("Failed to deserialize stock response.");
                await bus.ResponseWriter.WriteAsync(resp, ct);
                break;
        }
    }
}
