using System.Threading.Channels;
using Loris.Channels;
using Loris.Logging;
using Loris.Messages.Device;

namespace Loris.Background;

// TODO: consider paralleling DeviceConsumer

public class DeviceChannelConsumer(
    ILogger<DeviceChannelConsumer> logger,
    IDeviceChannelHandler deviceChannelHandler,
    ChannelReader<IDeviceMessage> deviceChannelReader
) : BackgroundService
{
    private readonly ILogger<DeviceChannelConsumer> _logger = logger;
    private readonly IDeviceChannelHandler _deviceChannelHandler = deviceChannelHandler;
    private readonly ChannelReader<IDeviceMessage> _deviceChannelReader = deviceChannelReader;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var deviceMessage = await _deviceChannelReader.ReadAsync(stoppingToken);
                await _deviceChannelHandler.HandleAsync(deviceMessage, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException) // Any other exception should not stop the app
            {
                _logger.BackgroundServiceExceptions(ex, nameof(DeviceChannelConsumer));
            }
        }
    }
}
