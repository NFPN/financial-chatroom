using System.Text;
using System.Text.Json;
using MediatR;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using FinancialChatRoom.Application.Chat.Commands;
using FinancialChatRoom.Infrastructure.Messaging;
using FinancialChatRoom.Web.Hubs;
using FinancialChatRoom.Web.Services;

namespace FinancialChatRoom.Web.BackgroundServices;

/// <summary>
/// Consumes stock quote responses and broadcasts them to chat rooms.
/// In server mode: reads from the <c>stock-responses</c> RabbitMQ queue.
/// In local mode: reads from the <see cref="InMemoryStockBus"/> response channel.
/// </summary>
public sealed class StockResponseConsumerService(
    IServiceScopeFactory scopeFactory,
    IHubContext<ChatHub> hubContext,
    ChatNotifier notifier,
    IServiceProvider serviceProvider,
    ILogger<StockResponseConsumerService> logger) : BackgroundService
{
    private const string Queue = "stock-responses";
    private IConnection? _connection;
    private IChannel? _channel;

    // Resolved at startup — present only in local/server mode respectively
    private readonly InMemoryStockBus? _inMemoryBus = serviceProvider.GetService<InMemoryStockBus>();
    private readonly RabbitMqSettings? _rabbitSettings = serviceProvider.GetService<IOptions<RabbitMqSettings>>()?.Value;

    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        _inMemoryBus is not null
            ? RunInMemoryAsync(stoppingToken)
            : RunRabbitMqAsync(stoppingToken);

    // ── In-memory (local mode) ────────────────────────────────────────────────

    private async Task RunInMemoryAsync(CancellationToken ct)
    {
        logger.LogInformation("StockResponseConsumer running in local (in-memory) mode.");

        await foreach (var response in _inMemoryBus!.ResponseReader.ReadAllAsync(ct))
        {
            await HandleResponseAsync(response.RoomId, response.Message);
        }
    }

    // ── RabbitMQ (server/Docker mode) ────────────────────────────────────────

    private async Task RunRabbitMqAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("StockResponseConsumer running in RabbitMQ mode.");
        await ConnectWithRetryAsync(stoppingToken);

        await _channel!.QueueDeclareAsync(Queue, durable: true, exclusive: false, autoDelete: false,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.ReceivedAsync += HandleRabbitMessageAsync;

        await _channel.BasicConsumeAsync(Queue, autoAck: false, consumer: consumer,
            cancellationToken: stoppingToken);

        await Task.Delay(Timeout.Infinite, stoppingToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
    }

    private async Task HandleRabbitMessageAsync(object sender, BasicDeliverEventArgs ea)
    {
        StockResponsePayload? response = null;
        try
        {
            var json = Encoding.UTF8.GetString(ea.Body.ToArray());
            response = JsonSerializer.Deserialize<StockResponsePayload>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (response is null)
            {
                await _channel!.BasicAckAsync(ea.DeliveryTag, multiple: false);
                return;
            }

            await HandleResponseAsync(response.RoomId, response.Message);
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
        var s = _rabbitSettings
            ?? throw new InvalidOperationException("RabbitMQ settings not configured for server mode.");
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
                logger.LogInformation("StockResponseConsumer connected to RabbitMQ (attempt {Attempt})", attempt);
                return;
            }
            catch (Exception ex) when (attempt < 10)
            {
                logger.LogWarning("RabbitMQ not ready (attempt {Attempt}/10): {Message}", attempt, ex.Message);
                await Task.Delay(TimeSpan.FromSeconds(5), ct);
            }
        }
    }

    // ── Shared logic ──────────────────────────────────────────────────────────

    private async Task HandleResponseAsync(Guid roomId, string messageText)
    {
        using var scope = scopeFactory.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var message = await mediator.Send(new SendMessageCommand(roomId, "StockBot", messageText));

        await notifier.BroadcastAsync(roomId, message);
        await hubContext.Clients.Group(roomId.ToString()).SendAsync("ReceiveMessage", message);
    }

    public override async Task StopAsync(CancellationToken ct)
    {
        try { if (_channel is not null) await _channel.DisposeAsync(); }
        catch (ObjectDisposedException) { }
        try { if (_connection is not null) await _connection.DisposeAsync(); }
        catch (ObjectDisposedException) { }
        await base.StopAsync(ct);
    }

    private sealed record StockResponsePayload(Guid RoomId, string Message);
}
