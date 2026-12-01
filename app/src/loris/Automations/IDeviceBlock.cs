using Loris.Data;
using Loris.Models;
using Microsoft.EntityFrameworkCore;

namespace Loris.Automations;

/// <summary>
/// Use this interface, if you want to use device in an automation.<br/>
/// This way we can track the automations that reference a device, and react to:<br/>
///
/// - device renaming<br/>
/// - device disconnection<br/>
/// </summary>
public interface IDeviceBlock
{
    public string DeviceFriendlyName { get; init; }

    public Task<Device?> GetDeviceAsync(
        IDbContextFactory<LorisDbContext> ctxFactory,
        CancellationToken cancellationToken
    );
}
