using System.Threading.Channels;
using Loris.Channels;
using Loris.Logging;
using Loris.Messages.Database;

namespace Loris.Background;

public class DbWriteChannelConsumer(
    ILogger<DbWriteChannelConsumer> logger,
    IDbWriteChannelHandler dbWriteChannelHandler,
    ChannelReader<IDbWriteMessage> dbWriteChannelReader
) : BackgroundService
{
    // TODO: consider paralleling DeviceConsumer

    private readonly ILogger<DbWriteChannelConsumer> _logger = logger;
    private readonly IDbWriteChannelHandler _dbWriteChannelHandler = dbWriteChannelHandler;
    private readonly ChannelReader<IDbWriteMessage> _dbWriteChannelReader = dbWriteChannelReader;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var deviceMessage = await _dbWriteChannelReader.ReadAsync(stoppingToken);
                await _dbWriteChannelHandler.HandleAsync(deviceMessage, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException) // Any other exception should not stop the app
            {
                _logger.BackgroundServiceExceptions(ex, nameof(DbWriteChannelConsumer));
            }
        }
    }
}
