using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using FinancialChatRoom.Bot.Models;
using FinancialChatRoom.Bot.Stooq;

namespace FinancialChatRoom.Bot.Services;

/// <summary>
/// Background service that consumes stock quote requests from the <c>stock-commands</c> queue,
/// fetches prices from the Stooq API, and publishes formatted responses to the <c>stock-responses</c> queue.
/// </summary>
public sealed class StockBotService(
    IOptions<RabbitMqSettings> options,
    StooqClient stooqClient,
    ILogger<StockBotService> logger) : BackgroundService
{
    private const string CommandQueue = "stock-commands";
    private const string ResponseQueue = "stock-responses";

    private IConnection? _connection;
    private IChannel? _channel;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await ConnectWithRetryAsync(stoppingToken);

        await _channel!.QueueDeclareAsync(CommandQueue, durable: true, exclusive: false, autoDelete: false,
            cancellationToken: stoppingToken);
        await _channel!.QueueDeclareAsync(ResponseQueue, durable: true, exclusive: false, autoDelete: false,
            cancellationToken: stoppingToken);

        // Process one message at a time
        await _channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false, cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.ReceivedAsync += HandleCommandAsync;

        await _channel.BasicConsumeAsync(CommandQueue, autoAck: false, consumer: consumer,
            cancellationToken: stoppingToken);

        logger.LogInformation("StockBot is listening on queue '{Queue}'", CommandQueue);
        await Task.Delay(Timeout.Infinite, stoppingToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
    }

    private async Task HandleCommandAsync(object sender, BasicDeliverEventArgs ea)
    {
        StockCommandMessage? command = null;
        try
        {
            var json = Encoding.UTF8.GetString(ea.Body.ToArray());
            command = JsonSerializer.Deserialize<StockCommandMessage>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (command is null)
            {
                await _channel!.BasicAckAsync(ea.DeliveryTag, multiple: false);
                return;
            }

            logger.LogInformation("Fetching quote for {StockCode}", command.StockCode);

            var close = await stooqClient.GetCloseAsync(command.StockCode);
            var msg = close is > 0
                ? $"{command.StockCode.ToUpperInvariant()} quote is ${close:F2} per share"
                : $"{command.StockCode.ToUpperInvariant()} quote is not available";

            await PublishResponseAsync(command.RoomId, msg);
            await _channel!.BasicAckAsync(ea.DeliveryTag, multiple: false);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error processing stock command for {StockCode}", command?.StockCode ?? "unknown");

            // Publish error message back to chat so the user knows something went wrong
            if (command is not null)
            {
                try
                {
                    await PublishResponseAsync(command.RoomId,
                        $"Could not retrieve quote for {command.StockCode.ToUpperInvariant()}. Please try again later.");
                }
                catch (Exception pubEx)
                {
                    logger.LogError(pubEx, "Failed to publish error response");
                }
            }

            await _channel!.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false);
        }
    }

    private async Task PublishResponseAsync(Guid roomId, string message)
    {
        var response = new StockResponseMessage { RoomId = roomId, Message = message };
        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(response));
        var props = new BasicProperties { Persistent = true };
        await _channel!.BasicPublishAsync("", ResponseQueue, false, props, body);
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
                logger.LogInformation("Bot connected to RabbitMQ on {Host}", s.Host);
                return;
            }
            catch (Exception ex) when (attempt < 10)
            {
                logger.LogWarning("Bot RabbitMQ connection attempt {Attempt}/10 failed: {Message}", attempt, ex.Message);
                await Task.Delay(TimeSpan.FromSeconds(5), ct);
            }
        }

        throw new InvalidOperationException("Could not connect to RabbitMQ after 10 attempts.");
    }

    public override async Task StopAsync(CancellationToken ct)
    {
        if (_channel is not null) await _channel.DisposeAsync();
        if (_connection is not null) await _connection.DisposeAsync();
        await base.StopAsync(ct);
    }
}
