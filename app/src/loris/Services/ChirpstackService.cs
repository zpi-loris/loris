using Chirpstack.Api;
using Loris.Data;
using Loris.Extensions;
using Loris.Logging;
using Loris.Models;
using Loris.Protocol;
using Loris.Results;

namespace loris.Services;

public class ChirpstackService(
    ILogger<ChirpstackService> logger,
    IStateCache stateCache,
    DeviceService.DeviceServiceClient downlinkClient
) : IChirpstackService
{
    // TODO: consider logging
    private readonly ILogger<ChirpstackService> _logger = logger;
    private readonly IStateCache _stateCache = stateCache;
    private readonly DeviceService.DeviceServiceClient _downlinkClient = downlinkClient;

    public async Task<Result> AcceptAsync(DevEui devEui, CancellationToken ct = default)
    {
        var downlink = new Downlink { Ping = new DownPing { Type = DownPingType.Hello } };
        var result = await _downlinkClient.EnqueueDownlinkAsync(downlink, devEui, ct);
        if (result.IsSuccess)
        {
            _logger.DownlinkScheduled(devEui, downlink);
        }
        else
        {
            _logger.DownlinkFailed(devEui, result.Error.Description);
        }
        return result;
    }

    public Task<Result> AcceptAsync(Guid deviceId, CancellationToken ct = default)
    {
        // TODO: consider what if cache miss
        var devEui = _stateCache[deviceId];
        return AcceptAsync(devEui, ct);
    }

    public async Task<Result> CallFunctionAsync(
        DevEui devEui,
        Call call,
        CancellationToken ct = default
    )
    {
        var downlink = new Downlink { Call = call };
        var result = await _downlinkClient.EnqueueDownlinkAsync(downlink, devEui, ct);
        if (result.IsSuccess)
        {
            _logger.DownlinkScheduled(devEui, downlink);
        }
        else
        {
            _logger.DownlinkFailed(devEui, result.Error.Description);
        }
        return result;
    }

    public Task<Result> CallFunctionAsync(Guid deviceId, Call call, CancellationToken ct = default)
    {
        // TODO: consider what if cache miss
        var devEui = _stateCache[deviceId];
        return CallFunctionAsync(devEui, call, ct);
    }

    public async Task<Result> DisconnectAsync(DevEui devEui, CancellationToken ct = default)
    {
        var downlink = new Downlink { Ping = new DownPing { Type = DownPingType.Disconnect } };
        var result = await _downlinkClient.EnqueueDownlinkAsync(downlink, devEui, ct);
        if (result.IsSuccess)
        {
            _logger.DownlinkScheduled(devEui, downlink);
        }
        else
        {
            _logger.DownlinkFailed(devEui, result.Error.Description);
        }
        return result;
    }

    public Task<Result> DisconnectAsync(Guid deviceId, CancellationToken ct = default)
    {
        // TODO: consider what if cache miss
        var devEui = _stateCache[deviceId];
        return DisconnectAsync(devEui, ct);
    }
}
