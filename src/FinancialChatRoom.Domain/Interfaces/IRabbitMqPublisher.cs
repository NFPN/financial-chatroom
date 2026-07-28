namespace FinancialChatRoom.Domain.Interfaces;

/// <summary>Publishes messages to a RabbitMQ queue.</summary>
public interface IRabbitMqPublisher
{
    /// <summary>Serializes <paramref name="message"/> as JSON and publishes it to the specified <paramref name="queue"/>.</summary>
    Task PublishAsync<T>(string queue, T message, CancellationToken ct = default);
}
