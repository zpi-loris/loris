using Loris.Data;
using Loris.Models;
using Microsoft.EntityFrameworkCore;

namespace Loris.Automations;

/// <summary>
/// Use this interface, if you want to use device's function in an automation.
/// </summary>
public interface IFunctionBlock : IDeviceBlock
{
    public string FunctionName { get; init; }

    public Task<Function?> GetFunctionAsync(
        IDbContextFactory<LorisDbContext> ctxFactory,
        CancellationToken cancellationToken
    );
}
