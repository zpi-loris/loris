using System.Threading.Channels;
using Loris.Channels;
using Loris.Logging;
using Loris.Messages.Database;

namespace Loris.Background;

public sealed class DbWriteChannelConsumer(
    ILogger<DbWriteChannelConsumer> logger,
    IDbWriteChannelHandler dbWriteChannelHandler,
    ChannelReader<IDbWriteMessage> dbWriteChannelReader
) : IHostedService, IDisposable
{
    private readonly List<Task> _tasks = [];
    private CancellationTokenSource _stoppingCts = null!;

    private readonly ILogger<DbWriteChannelConsumer> _logger = logger;
    private readonly IDbWriteChannelHandler _dbWriteChannelHandler = dbWriteChannelHandler;
    private readonly ChannelReader<IDbWriteMessage> _dbWriteChannelReader = dbWriteChannelReader;

    private readonly int _concurrency = Environment.ProcessorCount;

    private async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var dbWriteMessage = await _dbWriteChannelReader.ReadAsync(stoppingToken);
                await _dbWriteChannelHandler.HandleAsync(dbWriteMessage, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException) // Any other exception should not stop the app
            {
                _logger.BackgroundServiceExceptions(ex, nameof(DbWriteChannelConsumer));
            }
        }
    }

    // start <processor-count> channel handlers
    public Task StartAsync(CancellationToken cancellationToken)
    {
        _stoppingCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        for (int i = 0; i < _concurrency; i++)
        {
            _tasks.Add(Task.Run(() => ExecuteAsync(_stoppingCts.Token), _stoppingCts.Token));
        }
        return Task.CompletedTask;
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_tasks.Count > 0)
        {
            try
            {
                _stoppingCts.Cancel();
            }
            finally
            {
                foreach (var task in _tasks)
                {
                    await task.WaitAsync(cancellationToken)
                        .ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
                }
            }
        }
    }

    public void Dispose()
    {
        _stoppingCts?.Cancel();
    }
}
