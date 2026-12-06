using Chirpstack.Api;
using Loris.Data;
using Loris.Extensions;
using Loris.Logging;
using Loris.Models;
using Loris.Protocol;
using Loris.Results;
using Loris.Results.Errors;

namespace Loris.Downlinks;

public class ChirpstackService(
    ILogger<ChirpstackService> logger,
    IStateCache stateCache,
    DeviceService.DeviceServiceClient downlinkClient
) : IChirpstackService
{
    private readonly ILogger<ChirpstackService> _logger = logger;
    private readonly IStateCache _stateCache = stateCache;
    private readonly DeviceService.DeviceServiceClient _downlinkClient = downlinkClient;

    public async Task<Result> AcceptAsync(DevEui devEui, CancellationToken ct = default)
    {
        var downlink = new Downlink { Ping = new DownPing { Type = DownPingType.Hello } };
        var result = await _downlinkClient.EnqueueDownlinkAsync(downlink, devEui, ct);
        return result.Match(
            (id) =>
            {
                _logger.LogInformation("Downlink scheduled with Id {DownlinkId}", id);
                _logger.DownlinkScheduled(devEui, downlink);
                return Result.Success();
            },
            (err) =>
            {
                _logger.DownlinkFailed(devEui, result.Error.Description);
                return err;
            }
        );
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
        var result = await _downlinkClient.EnqueueDownlinkAsync(downlink, devEui, ct);
        return result.Match(
            (id) =>
            {
                _logger.LogInformation("Downlink scheduled with Id {DownlinkId}", id);
                _logger.DownlinkScheduled(devEui, downlink);
                return Result.Success();
            },
            (err) =>
            {
                _logger.DownlinkFailed(devEui, result.Error.Description);
                return err;
            }
        );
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
        var result = await _downlinkClient.EnqueueDownlinkAsync(downlink, devEui, ct);
        return result.Match(
            (id) =>
            {
                _logger.LogInformation("Downlink scheduled with Id {DownlinkId}", id);
                _logger.DownlinkScheduled(devEui, downlink);
                return Result.Success();
            },
            (err) =>
            {
                _logger.DownlinkFailed(devEui, result.Error.Description);
                return err;
            }
        );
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
}
