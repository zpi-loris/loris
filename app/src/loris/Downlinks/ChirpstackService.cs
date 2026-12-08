using Chirpstack.Api;
using Google.Protobuf;
using Loris.Data;
using Loris.Downlinks.Extensions;
using Loris.Logging;
using Loris.Models;
using Loris.Protocol;
using Loris.Results;
using Loris.Results.Errors;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Loris.Downlinks;

public class ChirpstackService(
    ILogger<ChirpstackService> logger,
    IStateCache stateCache,
    DeviceService.DeviceServiceClient downlinkClient,
    IOptions<DownlinkSettings> downlinkSettings,
    IDbContextFactory<LorisDbContext> ctxFactory
) : IChirpstackService
{
    private readonly ILogger<ChirpstackService> _logger = logger;
    private readonly IStateCache _stateCache = stateCache;
    private readonly DeviceService.DeviceServiceClient _downlinkClient = downlinkClient;
    private readonly DownlinkSettings _downlinkSettings = downlinkSettings.Value;
    private readonly IDbContextFactory<LorisDbContext> _ctxFactory = ctxFactory;

    // downlink serialization
    private readonly JsonFormatter _jsonFormatter = JsonFormatter.Default;

    public async Task<Result> AcceptAsync(DevEui devEui, CancellationToken ct = default)
    {
        var downlink = new Downlink { Ping = new DownPing { Type = DownPingType.Hello } };
        return await EnqueueDownlinkAsync(devEui, downlink, ct);
    }

    public Task<Result> AcceptAsync(Guid deviceId, CancellationToken ct = default)
    {
        // guard for cache miss
        try
        {
            var devEui = _stateCache[deviceId];
            return AcceptAsync(devEui, ct);
        }
        catch (KeyNotFoundException)
        {
            _logger.UnknownDevice(deviceId);
            return Task.FromResult(Result.Failure(DownlinkErrors.UnknownDevice(deviceId)));
        }
    }

    public async Task<Result> CallFunctionAsync(
        DevEui devEui,
        Call call,
        CancellationToken ct = default
    )
    {
        var downlink = new Downlink { Call = call };
        return await EnqueueDownlinkAsync(devEui, downlink, ct);
    }

    public Task<Result> CallFunctionAsync(Guid deviceId, Call call, CancellationToken ct = default)
    {
        // guard for cache miss
        try
        {
            var devEui = _stateCache[deviceId];
            return CallFunctionAsync(devEui, call, ct);
        }
        catch (KeyNotFoundException)
        {
            _logger.UnknownDevice(deviceId);
            return Task.FromResult(Result.Failure(DownlinkErrors.UnknownDevice(deviceId)));
        }
    }

    public async Task<Result> DisconnectAsync(DevEui devEui, CancellationToken ct = default)
    {
        var downlink = new Downlink { Ping = new DownPing { Type = DownPingType.Disconnect } };
        return await EnqueueDownlinkAsync(devEui, downlink, ct);
    }

    public Task<Result> DisconnectAsync(Guid deviceId, CancellationToken ct = default)
    {
        // guard for cache miss
        try
        {
            var devEui = _stateCache[deviceId];
            return DisconnectAsync(devEui, ct);
        }
        catch (KeyNotFoundException)
        {
            _logger.UnknownDevice(deviceId);
            return Task.FromResult(Result.Failure(DownlinkErrors.UnknownDevice(deviceId)));
        }
    }

    private async Task<Result> EnqueueDownlinkAsync(
        DevEui devEui,
        Downlink downlink,
        CancellationToken ct
    )
    {
        var result = await _downlinkClient.EnqueueDownlinkAsync(downlink, devEui, ct);
        if (result.IsFailure)
        {
            _logger.DownlinkFailed(devEui, result.Error.Description);
            return result.Error;
        }

        _logger.DownlinkScheduled(devEui, downlink);
        await SaveEnqueuedDownlinkAsync(downlink, result.Value);

        return Result.Success();
    }

    private async Task SaveEnqueuedDownlinkAsync(Downlink downlink, Guid id)
    {
        using var ctx = await _ctxFactory.CreateDbContextAsync();
        var now = DateTime.UtcNow;
        ctx.EnqueuedDownlinks.Add(
            new EnqueuedDownlink
            {
                QueueItemId = id,
                Downlink = _jsonFormatter.Format(downlink),
                Counter = _downlinkSettings.RetryCount,
                CreatedAt = now,
                UpdatedAt = now,
            }
        );
        await ctx.SaveChangesAsync();
    }
}
