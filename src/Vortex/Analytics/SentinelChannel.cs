using System.Threading.Channels;

namespace Vortex.Analytics;

public static class SentinelChannel
{
    private static readonly Channel<TransactionEvent> _channel =
        Channel.CreateUnbounded<TransactionEvent>(
            new UnboundedChannelOptions { SingleReader = true });

    public static ChannelWriter<TransactionEvent> Writer => _channel.Writer;
    public static ChannelReader<TransactionEvent> Reader => _channel.Reader;
}
