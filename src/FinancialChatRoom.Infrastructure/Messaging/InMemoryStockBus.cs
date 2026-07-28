using System.Threading.Channels;

namespace FinancialChatRoom.Infrastructure.Messaging;

/// <summary>
/// In-process replacement for RabbitMQ (local / installer mode).
/// Holds two unbounded channels: one for stock commands, one for stock responses.
/// Register as Singleton so all hosted services share the same channel instances.
/// </summary>
public sealed class InMemoryStockBus : IAsyncDisposable
{
    private readonly Channel<InMemoryStockCommand> _commands =
        Channel.CreateUnbounded<InMemoryStockCommand>(new UnboundedChannelOptions { SingleReader = true });

    private readonly Channel<InMemoryStockResponse> _responses =
        Channel.CreateUnbounded<InMemoryStockResponse>(new UnboundedChannelOptions { SingleReader = true });

    public ChannelWriter<InMemoryStockCommand> CommandWriter => _commands.Writer;
    public ChannelReader<InMemoryStockCommand> CommandReader => _commands.Reader;

    public ChannelWriter<InMemoryStockResponse> ResponseWriter => _responses.Writer;
    public ChannelReader<InMemoryStockResponse> ResponseReader => _responses.Reader;

    public ValueTask DisposeAsync()
    {
        _commands.Writer.TryComplete();
        _responses.Writer.TryComplete();
        return ValueTask.CompletedTask;
    }
}
