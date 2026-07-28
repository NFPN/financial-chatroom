using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using FinancialChatRoom.Domain.Interfaces;

namespace FinancialChatRoom.Infrastructure.Messaging;

/// <summary>
/// Publishes JSON-serialized messages to RabbitMQ durable queues.
/// Uses lazy connection establishment and disposes resources on shutdown.
/// </summary>
public sealed class RabbitMqPublisher(IOptions<RabbitMqSettings> options) : IRabbitMqPublisher, IAsyncDisposable
{
    private IConnection? _connection;
    private IChannel? _channel;
    private readonly SemaphoreSlim _lock = new(1, 1);

    /// <inheritdoc/>
    public async Task PublishAsync<T>(string queue, T message, CancellationToken ct = default)
    {
        await EnsureConnectedAsync(ct);

        await _channel!.QueueDeclareAsync(
            queue, durable: true, exclusive: false, autoDelete: false,
            cancellationToken: ct);

        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message));
        var props = new BasicProperties { Persistent = true };

        await _channel.BasicPublishAsync(
            exchange: "", routingKey: queue, mandatory: false,
            basicProperties: props, body: body, cancellationToken: ct);
    }

    private async Task EnsureConnectedAsync(CancellationToken ct)
    {
        if (_connection?.IsOpen == true) return;

        await _lock.WaitAsync(ct);
        try
        {
            if (_connection?.IsOpen == true) return;

            var s = options.Value;
            var factory = new ConnectionFactory
            {
                HostName = s.Host,
                Port = s.Port,
                UserName = s.Username,
                Password = s.Password
            };

            _connection = await factory.CreateConnectionAsync(ct);
            _channel = await _connection.CreateChannelAsync(cancellationToken: ct);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_channel is not null) await _channel.DisposeAsync();
        if (_connection is not null) await _connection.DisposeAsync();
        _lock.Dispose();
    }
}
