using Loris.Messages.Device;

namespace Loris.Downlinks;

public interface IAckChannelHandler
{
    public Task HandleAsync(AckMessage message, CancellationToken stoppingToken);
}
