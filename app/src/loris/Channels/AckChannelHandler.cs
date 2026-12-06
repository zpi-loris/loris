using Loris.Data;
using Loris.Messages.Device;
using Microsoft.EntityFrameworkCore;

namespace Loris.Channels;

public class AckChannelHandler(
    ILogger<AckChannelHandler> logger,
    IDbContextFactory<LorisDbContext> ctxFactory
) : IAckChannelHandler
{
    private readonly ILogger<AckChannelHandler> _logger = logger;
    private readonly IDbContextFactory<LorisDbContext> _ctxFactory = ctxFactory;

    public async Task HandleAsync(AckMessage message, CancellationToken stoppingToken)
    {
        using var ctx = await _ctxFactory.CreateDbContextAsync(stoppingToken);
    }
}
