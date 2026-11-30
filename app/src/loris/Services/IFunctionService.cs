using Loris.Contracts.Function;
using Loris.Models;
using Loris.Results;

namespace Loris.Services;

public interface IFunctionService
{
    public Task<Result> CallFunction(
        Guid id,
        CallFunctionRequest? request,
        CancellationToken ct = default
    );
    public Task<Result> CallFunction(
        DevEui devEui,
        int deviceFunctionId,
        CallFunctionRequest? request,
        CancellationToken ct = default
    );
}
