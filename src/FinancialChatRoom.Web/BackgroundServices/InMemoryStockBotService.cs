using FinancialChatRoom.Bot.Stooq;
using FinancialChatRoom.Infrastructure.Messaging;

namespace FinancialChatRoom.Web.BackgroundServices;

/// <summary>
/// Embedded stock bot for local / installer mode.
/// Reads stock commands from <see cref="InMemoryStockBus.CommandReader"/>,
/// fetches prices from Stooq, and writes responses back to <see cref="InMemoryStockBus.ResponseWriter"/>.
/// Only registered when <c>UseLocalMode</c> is <c>true</c>.
/// </summary>
public sealed class InMemoryStockBotService(
    InMemoryStockBus bus,
    StooqClient stooqClient,
    ILogger<InMemoryStockBotService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("InMemoryStockBot is listening for stock commands.");

        await foreach (var command in bus.CommandReader.ReadAllAsync(stoppingToken))
        {
            try
            {
                logger.LogInformation("Fetching quote for {StockCode}", command.StockCode);

                var close = await stooqClient.GetCloseAsync(command.StockCode, stoppingToken);
                var msg = close is > 0
                    ? $"{command.StockCode.ToUpperInvariant()} quote is ${close:F2} per share"
                    : $"{command.StockCode.ToUpperInvariant()} quote is not available";

                await bus.ResponseWriter.WriteAsync(
                    new InMemoryStockResponse(command.RoomId, msg), stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error processing stock command for {StockCode}", command.StockCode);
                try
                {
                    await bus.ResponseWriter.WriteAsync(new InMemoryStockResponse(
                        command.RoomId,
                        $"Could not retrieve quote for {command.StockCode.ToUpperInvariant()}. Please try again later."),
                        stoppingToken);
                }
                catch (Exception pubEx)
                {
                    logger.LogError(pubEx, "Failed to write error response to channel.");
                }
            }
        }
    }
}
