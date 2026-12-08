using System.Threading.Channels;
using Loris.Downlinks;
using Loris.Logging;
using Loris.Messages.Device;

namespace Loris.Background;

public class ConfirmedDownlinkWorker(
    ILogger<ConfirmedDownlinkWorker> logger,
    ChannelReader<AckMessage> channelReader,
    IAckChannelHandler handler
) : BackgroundService
{
    private readonly ILogger<ConfirmedDownlinkWorker> _logger = logger;
    private readonly ChannelReader<AckMessage> _channelReader = channelReader;
    private readonly IAckChannelHandler _handler = handler;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var message = await _channelReader.ReadAsync(stoppingToken);
                await _handler.HandleAsync(message, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException) // Any other exception should not stop the app
            {
                _logger.BackgroundServiceExceptions(ex, nameof(ConfirmedDownlinkWorker));
            }
        }
    }
}
