using Loris.Contracts.Function;
using Loris.Data;
using Loris.Downlinks;
using Loris.Models;
using Loris.Protocol;
using Loris.Results;
using Loris.Results.Errors;
using Microsoft.EntityFrameworkCore;

namespace Loris.Services;

public class FunctionService(
    ILogger<FunctionService> logger,
    IChirpstackService chirpstackService,
    LorisDbContext ctx
) : IFunctionService
{
    private readonly ILogger<FunctionService> _logger = logger;
    private readonly IChirpstackService _chirpstackService = chirpstackService;
    private readonly LorisDbContext _ctx = ctx;

    public async Task<Result> CallFunction(
        Guid id,
        CallFunctionRequest? request,
        int? wakeAfter,
        CancellationToken ct = default
    )
    {
        var function = _ctx
            .Functions.Include(f => f.Device)
            .FirstOrDefault(f => f.FunctionId == id);

        if (function is null)
        {
            return Result.Failure(FunctionErrors.NotFound(id));
        }

        var call = new Call { FunctionId = function.DeviceFunctionId };

        if (wakeAfter.HasValue)
        {
            call.WakeAfterSecs = wakeAfter.Value;
        }

        switch ((function.ArgType, request?.Arg))
        {
            case (FuncArgType.Float, float floatVal):
                call.FloatVal = floatVal;
                break;
            case (FuncArgType.Float, int intVal):
                call.FloatVal = Convert.ToSingle(intVal);
                break;
            case (FuncArgType.Int, int intVal):
                call.IntVal = intVal;
                break;
            case (FuncArgType.Bool, bool boolVal):
                call.BoolVal = boolVal;
                break;
            case (FuncArgType.String, string strVal):
                call.StrVal = strVal;
                break;
            case (FuncArgType.Void, null):
                break;
            default:
                return Result.Failure(
                    FunctionErrors.InvalidArgument(
                        function.ArgType.ToString(),
                        request?.ToString() ?? "null"
                    )
                );
        }

        return await _chirpstackService.CallFunctionAsync(function.Device.DevEui, call, ct);
    }

    public async Task<Result> CallFunction(
        DevEui devEui,
        int functionId,
        CallFunctionRequest? arg,
        int? wakeAfter,
        CancellationToken ct = default
    ) => throw new NotImplementedException();
}
