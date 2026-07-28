using System.Text;
using System.Text.Json;
using MediatR;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using FinancialChatRoom.Api.Hubs;
using FinancialChatRoom.Application.Chat.Commands;
using FinancialChatRoom.Infrastructure.Messaging;

namespace FinancialChatRoom.Api.Services;

/// <summary>
/// Background service that consumes stock quote responses from the <c>stock-responses</c> RabbitMQ queue,
/// persists them as bot messages, and broadcasts them to connected clients via SignalR.
/// </summary>
public sealed class StockResponseConsumerService(
    IOptions<RabbitMqSettings> options,
    IHubContext<ChatHub> hubContext,
    IServiceScopeFactory scopeFactory,
    ILogger<StockResponseConsumerService> logger) : BackgroundService
{
    private const string Queue = "stock-responses";
    private IConnection? _connection;
    private IChannel? _channel;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await ConnectWithRetryAsync(stoppingToken);

        await _channel!.QueueDeclareAsync(Queue, durable: true, exclusive: false, autoDelete: false,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.ReceivedAsync += HandleMessageAsync;

        await _channel.BasicConsumeAsync(Queue, autoAck: false, consumer: consumer,
            cancellationToken: stoppingToken);

        // Keep the service alive until cancellation
        await Task.Delay(Timeout.Infinite, stoppingToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
    }

    private async Task HandleMessageAsync(object sender, BasicDeliverEventArgs ea)
    {
        StockResponse? response = null;
        try
        {
            var json = Encoding.UTF8.GetString(ea.Body.ToArray());
            response = JsonSerializer.Deserialize<StockResponse>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (response is null)
            {
                await _channel!.BasicAckAsync(ea.DeliveryTag, multiple: false);
                return;
            }

            // Save bot message to DB using a scoped service
            using var scope = scopeFactory.CreateScope();
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            var message = await mediator.Send(new SendMessageCommand(response.RoomId, "StockBot", response.Message));

            // Broadcast to all clients in the room
            await hubContext.Clients
                .Group(response.RoomId.ToString())
                .SendAsync("ReceiveMessage", message);

            await _channel!.BasicAckAsync(ea.DeliveryTag, multiple: false);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to process stock response for room {RoomId}", response?.RoomId);
            await _channel!.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false);
        }
    }

    private async Task ConnectWithRetryAsync(CancellationToken ct)
    {
        var s = options.Value;
        var factory = new ConnectionFactory
        {
            HostName = s.Host,
            Port = s.Port,
            UserName = s.Username,
            Password = s.Password
        };

        for (var attempt = 1; attempt <= 10; attempt++)
        {
            try
            {
                _connection = await factory.CreateConnectionAsync(ct);
                _channel = await _connection.CreateChannelAsync(cancellationToken: ct);
                logger.LogInformation("Connected to RabbitMQ (attempt {Attempt})", attempt);
                return;
            }
            catch (Exception ex) when (attempt < 10)
            {
                logger.LogWarning("RabbitMQ not ready (attempt {Attempt}/10): {Message}", attempt, ex.Message);
                await Task.Delay(TimeSpan.FromSeconds(5), ct);
            }
        }
    }

    public override async Task StopAsync(CancellationToken ct)
    {
        // Dispose channel before connection. ObjectDisposedException can occur when the
        // AutorecoveringConnection's internal semaphore is already gone (e.g. in tests where
        // containers shut down concurrently), so we swallow it during shutdown.
        try
        {
            if (_channel is not null) await _channel.DisposeAsync();
        }
        catch (ObjectDisposedException) { }

        try
        {
            if (_connection is not null) await _connection.DisposeAsync();
        }
        catch (ObjectDisposedException) { }

        await base.StopAsync(ct);
    }

    private sealed record StockResponse(Guid RoomId, string Message);
}
