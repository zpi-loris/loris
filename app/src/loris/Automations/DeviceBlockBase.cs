using System.Text.Json.Serialization;
using Loris.Data;
using Loris.Models;
using Microsoft.EntityFrameworkCore;

namespace Loris.Automations;

public abstract class DeviceBlockBase : IDeviceBlockDto
{
    [JsonPropertyName("device")]
    public required string DeviceFriendlyName { get; init; }

    private Device? _device = null;
    private bool _cached = false;

    public async Task<Device?> GetDeviceAsync(
        IDbContextFactory<LorisDbContext> ctxFactory,
        CancellationToken cancellationToken
    )
    {
        if (_cached)
        {
            return _device;
        }

        using var ctx = await ctxFactory.CreateDbContextAsync(cancellationToken);

        _device = await ctx
            .Devices.Where(d => d.DeviceStatus == DeviceStatus.ACTIVE)
            .SingleOrDefaultAsync(d => d.FriendlyName == DeviceFriendlyName, cancellationToken);

        _cached = true;

        return _device;
    }
}
