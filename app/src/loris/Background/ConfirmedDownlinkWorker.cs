using System.Threading.Channels;
using Loris.Messages.Device;

namespace Loris.Background;

public class RetryDownlinkWorker(ChannelReader<AckMessage> channelReader) : BackgroundService
{
    private readonly ChannelReader<AckMessage> _channelReader = channelReader;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested) { }
    }
}
