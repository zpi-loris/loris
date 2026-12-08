using Chirpstack.Api;
using Loris.Data;
using Loris.Downlinks.Extensions;
using Loris.Logging;
using Loris.Messages.Device;
using Loris.Models;
using Loris.Protocol;
using Microsoft.EntityFrameworkCore;

namespace Loris.Downlinks;

public class AckChannelHandler(
    ILogger<AckChannelHandler> logger,
    IDbContextFactory<LorisDbContext> ctxFactory,
    DeviceService.DeviceServiceClient downlinkClient
) : IAckChannelHandler
{
    private readonly ILogger<AckChannelHandler> _logger = logger;
    private readonly IDbContextFactory<LorisDbContext> _ctxFactory = ctxFactory;
    private readonly DeviceService.DeviceServiceClient _downlinkClient = downlinkClient;

    public async Task HandleAsync(AckMessage message, CancellationToken stoppingToken)
    {
        using var ctx = await _ctxFactory.CreateDbContextAsync(stoppingToken);
        var enqueued = await ctx.EnqueuedDownlinks.FindAsync(
            [message.QueueItemId],
            cancellationToken: stoppingToken
        );

        switch ((message.Acknowledged, enqueued))
        {
            case (true, _):
                await HandleAcknowledgedAsync(ctx, enqueued, message);
                break;
            case (false, { }):
                await HandleNotAcknowledgedAsync(ctx, enqueued, message, stoppingToken);
                break;
            case (false, null):
                _logger.ExhaustedRetryPolicy(message.QueueItemId, message.DevEui);
                break;
        }
    }

    private async Task HandleAcknowledgedAsync(
        LorisDbContext ctx,
        EnqueuedDownlink? enqueued,
        AckMessage message
    )
    {
        _logger.DownlinkAcknowledged(message.QueueItemId, message.DevEui);
        if (enqueued is not null)
        {
            ctx.Remove(enqueued);
        }
        await ctx.SaveChangesAsync();
    }

    private async Task HandleNotAcknowledgedAsync(
        LorisDbContext ctx,
        EnqueuedDownlink enqueued,
        AckMessage message,
        CancellationToken stoppingToken
    )
    {
        _logger.DownlinkRetry(message.QueueItemId, message.DevEui, enqueued.Counter);
        Downlink downlink;
        try
        {
            downlink = Downlink.Parser.ParseJson(enqueued.Downlink);
        }
        catch (Exception ex)
        {
            _logger.DownlinkDeserializationFailed(message.QueueItemId, ex);
            return;
        }

        var result = await _downlinkClient.EnqueueDownlinkAsync(
            downlink,
            message.DevEui,
            stoppingToken
        );
        if (result.IsFailure)
        {
            _logger.DownlinkFailed(message.DevEui, result.Error.Description);
            ctx.Remove(enqueued);
        }

        enqueued.UpdatedAt = DateTime.UtcNow;
        enqueued.Counter--;

        if (enqueued.Counter <= 0)
        {
            ctx.Remove(enqueued);
        }

        await ctx.SaveChangesAsync(CancellationToken.None);
    }
}
