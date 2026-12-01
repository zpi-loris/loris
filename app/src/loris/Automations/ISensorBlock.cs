using Loris.Data;
using Loris.Models;
using Microsoft.EntityFrameworkCore;

namespace Loris.Automations;

/// <summary>
/// Use this interface, if you want to use device's sensor in an automation.
/// </summary>
public interface ISensorBlock : IDeviceBlock
{
    public string SensorName { get; init; }

    public Task<Sensor?> GetSensorAsync(
        IDbContextFactory<LorisDbContext> ctxFactory,
        CancellationToken cancellationToken
    );
}
