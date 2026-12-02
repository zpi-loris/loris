using System.Text.Json.Serialization;
using Loris.Data;
using Loris.Models;
using Microsoft.EntityFrameworkCore;

namespace Loris.Automations;

public abstract record FunctionBlockBase : DeviceBlockBase, IFunctionBlock
{
    [JsonPropertyName("function")]
    public required string FunctionName { get; init; }

    private Function? _function = null;
    private bool _cached = false;

    public async Task<Function?> GetFunctionAsync(
        LorisDbContext ctx,
        CancellationToken cancellationToken
    )
    {
        if (_cached)
        {
            return _function;
        }

        var device = await GetDeviceAsync(ctx, cancellationToken);

        if (device is null)
        {
            _cached = true;
            return null;
        }

        _function = await ctx
            .Functions.AsNoTracking()
            .SingleOrDefaultAsync(
                s => s.DeviceId == device.DeviceId && s.Name == FunctionName,
                cancellationToken
            );

        _cached = true;
        return _function;
    }
}
