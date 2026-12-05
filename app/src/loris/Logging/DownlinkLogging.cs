using Loris.Models;
using Loris.Protocol;

namespace Loris.Logging;

public static partial class DownlinkLogging
{
    [LoggerMessage(
        EventId = 6001,
        EventName = nameof(DownlinkFailed),
        Level = LogLevel.Warning,
        Message = "Failed to send downlink to device {DevEui}: {Message}"
    )]
    public static partial void DownlinkFailed(this ILogger logger, DevEui devEui, string message);

    [LoggerMessage(
        EventId = 6002,
        EventName = nameof(DownlinkScheduled),
        Level = LogLevel.Information,
        Message = "{downlink} Downlink scheduled for device {devEui} with message"
    )]
    public static partial void DownlinkScheduled(
        this ILogger logger,
        DevEui devEui,
        Downlink downlink
    );

    [LoggerMessage(
        EventId = 6003,
        EventName = nameof(UnknownDevice),
        Level = LogLevel.Warning,
        Message = "Device Id {deviceId} not found in cache, cannot send downlink"
    )]
    public static partial void UnknownDevice(this ILogger logger, Guid deviceId);
}
