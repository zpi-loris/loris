using System.Text.Json.Serialization;
using Loris.Data;
using Loris.Models;
using Microsoft.EntityFrameworkCore;

namespace Loris.Automations;

public abstract record SensorBlockBase : DeviceBlockBase, ISensorBlock
{
    [JsonPropertyName("sensor")]
    public required string SensorName { get; init; }

    private Sensor? _sensor = null;
    private bool _cached = false;

    public async Task<Sensor?> GetSensorAsync(
        LorisDbContext ctx,
        CancellationToken cancellationToken
    )
    {
        if (_cached)
        {
            return _sensor;
        }

        var device = await GetDeviceAsync(ctx, cancellationToken);

        if (device is null)
        {
            _cached = true;
            return null;
        }

        _sensor = await ctx
            .Sensors.AsNoTracking()
            .SingleOrDefaultAsync(
                s => s.DeviceId == device.DeviceId && s.Name == SensorName,
                cancellationToken
            );

        _cached = true;
        return _sensor;
    }
}
