using Loris.Data;
using Loris.Protocol;
using Loris.Results;
using loris.Services;
using Microsoft.EntityFrameworkCore;

namespace Loris.Automations.Actions.DeviceCall;

public class DeviceCallActionCompiler(
    IDbContextFactory<LorisDbContext> ctxFactory,
    IChirpstackService chirpstackService
) : ActionCompilerBase<DeviceCallActionDto>
{
    private readonly IDbContextFactory<LorisDbContext> _ctxFactory = ctxFactory;
    private readonly IChirpstackService _chirpstackService = chirpstackService;

    // lookups
    private const string DEVICE_FUNCTION_ID = "DeviceFunctionId";
    private const string DEVICE_ID = "DeviceId";
    private const string FUNC_ARG_TYPE = "FuncArgType";

    protected override async Task<BlockValidationResult> ValidateAsync(
        DeviceCallActionDto dto,
        CancellationToken cancellationToken
    )
    {
        using var ctx = await _ctxFactory.CreateDbContextAsync(cancellationToken);

        var device = await dto.GetDeviceAsync(ctx, cancellationToken);
        if (device is null)
        {
            return BlockValidationResult.Failure([
                new BlockError(
                    nameof(dto.DeviceFriendlyName),
                    dto.DeviceFriendlyName,
                    "There is no device with given Friendly Name"
                ),
            ]);
        }

        var function = await dto.GetFunctionAsync(ctx, cancellationToken);
        if (function is null)
        {
            return BlockValidationResult.Failure([
                new BlockError(
                    nameof(dto.FunctionName),
                    dto.FunctionName,
                    $"[{dto.DeviceFriendlyName}] device does not have function called [{dto.FunctionName}]"
                ),
            ]);
        }

        var isValidValue = (function.ArgType, dto.Value) switch
        {
            (FuncArgType.Float, float) => true,
            (FuncArgType.Float, int) => true,
            (FuncArgType.Int, int) => true,
            (FuncArgType.Bool, bool) => true,
            (FuncArgType.String, string) => true,
            (FuncArgType.Void, null) => true,
            _ => false,
        };

        if (!isValidValue)
        {
            return BlockValidationResult.Failure([
                new BlockError(
                    nameof(dto.Value),
                    dto.Value?.ToString() ?? "",
                    function.ArgType == FuncArgType.Void
                        ? "Function does not accept values"
                        : $"Function accept values of type {function.ArgType}"
                ),
            ]);
        }

        var lookup = new Dictionary<string, object>
        {
            { DEVICE_ID, device.DeviceId },
            { DEVICE_FUNCTION_ID, function.DeviceFunctionId },
            { FUNC_ARG_TYPE, function.ArgType },
        };

        return BlockValidationResult.Success(lookup);
    }

    protected override Func<CancellationToken, Task<Result<IActionDto>>> Compile(
        DeviceCallActionDto dto,
        LookupContext? lookup
    )
    {
        var deviceId = lookup!.Get<Guid>(DEVICE_ID);
        Call call = new() { FunctionId = lookup!.Get<int>(DEVICE_FUNCTION_ID) };

        switch (lookup!.Get<FuncArgType>(FUNC_ARG_TYPE))
        {
            case FuncArgType.Float:
                call.FloatVal = Convert.ToSingle(dto.Value);
                break;
            case FuncArgType.Int:
                call.IntVal = (int)dto.Value!;
                break;
            case FuncArgType.Bool:
                call.BoolVal = (bool)dto.Value!;
                break;
            case FuncArgType.String:
                call.StrVal = (string)dto.Value!;
                break;
            default:
                break;
        }

        if (dto.WakeAfter.HasValue)
        {
            call.WakeAfterSecs = dto.WakeAfter.Value;
        }

        return CompileCall(deviceId, call, dto, _chirpstackService);
    }

    // this is deferred call, so we use deviceId instead of DevEui
    // so the automation always points to the correct device even if DevEui changes
    private static Func<CancellationToken, Task<Result<IActionDto>>> CompileCall(
        Guid deviceId,
        Call call,
        IActionDto dto,
        IChirpstackService service
    ) =>
        async (token) =>
        {
            var result = await service.CallFunctionAsync(deviceId, call, token);
            return result.Match(() => Result<IActionDto>.Success(dto), err => err);
        };
}
