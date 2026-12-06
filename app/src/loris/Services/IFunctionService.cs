using Loris.Contracts.Function;
using Loris.Models;
using Loris.Results;

namespace Loris.Services;

public interface IFunctionService
{
    public Task<Result> CallFunction(
        Guid id,
        CallFunctionRequest? request,
        int? wakeAfter,
        CancellationToken ct = default
    );
    public Task<Result> CallFunction(
        DevEui devEui,
        int deviceFunctionId,
        CallFunctionRequest? request,
        int? wakeAfter,
        CancellationToken ct = default
    );
}
