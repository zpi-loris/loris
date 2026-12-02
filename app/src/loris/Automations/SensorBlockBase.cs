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
        IDbContextFactory<LorisDbContext> ctxFactory,
        CancellationToken cancellationToken
    )
    {
        if (_cached)
        {
            return _sensor;
        }

        var device = await GetDeviceAsync(ctxFactory, cancellationToken);

        if (device is null)
        {
            _cached = true;
            return null;
        }

        using var ctx = await ctxFactory.CreateDbContextAsync(cancellationToken);

        _sensor = await ctx.Sensors.SingleOrDefaultAsync(
            s => s.DeviceId == device.DeviceId && s.Name == SensorName,
            cancellationToken
        );

        _cached = true;
        return _sensor;
    }
}
