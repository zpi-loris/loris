using Loris.Data;
using Loris.Protocol;
using Microsoft.EntityFrameworkCore;
using static Loris.Automations.Helpers.Sensor;

namespace Loris.Automations.Conditions.Sensor;

public class SensorConditionCompiler(IDbContextFactory<LorisDbContext> ctxFactory)
    : ConditionCompilerBase<SensorConditionDto>
{
    private readonly IDbContextFactory<LorisDbContext> _ctxFactory = ctxFactory;

    private const string SENSOR = "Sensor";
    private const string SENSOR_CONDITION_TYPE = "ConditionType";

    private enum ConditionType
    {
        StateIs,
        StateNot,
        StateWithLimit,
    }

    protected override async Task<BlockValidationResult> ValidateAsync(
        SensorConditionDto dto,
        CancellationToken cancellationToken
    )
    {
        var errors = new List<BlockError>();
        using var ctx = await _ctxFactory.CreateDbContextAsync(cancellationToken);

        if (
            !(
                dto.Is is not null // sensor is
                ^ dto.Not is not null // sensor is not
                ^ (dto.Below is not null || dto.Above is not null) // sensor below and/or above
            )
        )
        {
            errors.Add(
                new BlockError(
                    "",
                    "",
                    $"You need to choose between {
                        string.Join(
                            ",",
                            nameof(dto.Is),
                            nameof(dto.Not),
                            nameof(dto.Above),
                            nameof(dto.Below))
                    } or a composition of {
                        string.Join(
                            ",",
                            nameof(dto.Above),
                            nameof(dto.Below))
                    } or none specified"
                )
            );
        }

        var device = await dto.GetDeviceAsync(ctx, cancellationToken);
        if (device is null)
        {
            errors.Add(
                new BlockError(
                    nameof(dto.DeviceFriendlyName),
                    dto.DeviceFriendlyName,
                    "There is no device with given Friendly Name"
                )
            );
            return errors;
        }

        var sensor = await dto.GetSensorAsync(ctx, cancellationToken);
        if (sensor is null)
        {
            errors.Add(
                new BlockError(
                    nameof(dto.SensorName),
                    dto.SensorName,
                    $"[{dto.DeviceFriendlyName}] device does not have sensor called [{dto.SensorName}]"
                )
            );
            return errors;
        }

        if (errors.Count > 0)
        {
            return errors;
        }

        if (dto.Is is not null)
            return ValidateIs(sensor, dto);

        if (dto.Not is not null)
            return ValidateNot(sensor, dto);

        if (dto.Above is not null || dto.Below is not null)
            return ValidateWithLimit(sensor, dto);

        // this should not happen
        throw new InvalidOperationException("Invalid sensor condition configuration");
    }

    private static BlockValidationResult ValidateIs(Models.Sensor sensor, SensorConditionDto dto)
    {
        if (IsValueMatching(sensor, dto.Is))
        {
            return BlockValidationResult.Success(
                new Dictionary<string, object>
                {
                    { SENSOR, sensor },
                    { SENSOR_CONDITION_TYPE, ConditionType.StateIs },
                }
            );
        }
        else
        {
            return BlockValidationResult.Failure([
                new BlockError(
                    nameof(dto.Is),
                    dto.Is?.ToString() ?? "",
                    $"You must specify value of type: {sensor.ValueType} for sensor: {sensor.Name}"
                ),
            ]);
        }
    }

    private static BlockValidationResult ValidateNot(Models.Sensor sensor, SensorConditionDto dto)
    {
        if (IsValueMatching(sensor, dto.Not))
        {
            return BlockValidationResult.Success(
                new Dictionary<string, object>
                {
                    { SENSOR, sensor },
                    { SENSOR_CONDITION_TYPE, ConditionType.StateNot },
                }
            );
        }
        else
        {
            return BlockValidationResult.Failure([
                new BlockError(
                    nameof(dto.Not),
                    dto.Not?.ToString() ?? "",
                    $"You must specify value of type: {sensor.ValueType} for sensor: {sensor.Name}"
                ),
            ]);
        }
    }

    // TODO: extract common validation logic for above/below between
    // sensor condition and sensor trigger
    private static BlockValidationResult ValidateWithLimit(
        Models.Sensor sensor,
        SensorConditionDto dto
    )
    {
        var errors = new List<BlockError>();
        if (!IsNumeric(sensor))
        {
            errors.Add(
                new BlockError(
                    nameof(dto.SensorName),
                    dto.SensorName,
                    $"Sensor of type {sensor.ValueType} does not support below/above limiting"
                )
            );
        }

        if (!IsValidInterval(sensor, dto.Below, dto.Above))
        {
            errors.Add(
                new BlockError(
                    "{" + nameof(dto.Above) + "," + nameof(dto.Below) + "}",
                    "",
                    $"{nameof(dto.Above)} must be lower than {nameof(dto.Below)}"
                )
            );
        }

        if (errors.Count > 0)
        {
            return errors;
        }

        return BlockValidationResult.Success(
            new Dictionary<string, object>
            {
                { SENSOR, sensor },
                { SENSOR_CONDITION_TYPE, ConditionType.StateWithLimit },
            }
        );
    }

    protected override Func<IStateCache, bool> Compile(
        SensorConditionDto dto,
        LookupContext? lookup
    )
    {
        var sensor = lookup!.Get<Models.Sensor>(SENSOR);
        var conditionType = lookup!.Get<ConditionType>(SENSOR_CONDITION_TYPE);

        return conditionType switch
        {
            ConditionType.StateIs => CompileIs(sensor, dto),
            ConditionType.StateNot => CompileNot(sensor, dto),
            ConditionType.StateWithLimit => CompileWithLimit(sensor, dto),
            _ => throw new NotImplementedException(),
        };
    }

    private static Func<IStateCache, bool> CompileIs(
        Models.Sensor sensor,
        SensorConditionDto dto
    ) =>
        sensor.ValueType switch
        {
            SensorValueType.Float => IsCondition(sensor.SensorId, Convert.ToSingle(dto.Is)),
            SensorValueType.Int => IsCondition(sensor.SensorId, (int)dto.Is!),
            SensorValueType.Bool => IsCondition(sensor.SensorId, (bool)dto.Is!),
            SensorValueType.Text => IsCondition(sensor.SensorId, (string)dto.Is!),
            _ => static (_) => false,
        };

    private static Func<IStateCache, bool> CompileNot(
        Models.Sensor sensor,
        SensorConditionDto dto
    ) =>
        sensor.ValueType switch
        {
            SensorValueType.Float => NotCondition(sensor.SensorId, Convert.ToSingle(dto.Not)),
            SensorValueType.Int => NotCondition(sensor.SensorId, (int)dto.Not!),
            SensorValueType.Bool => NotCondition(sensor.SensorId, (bool)dto.Not!),
            SensorValueType.Text => NotCondition(sensor.SensorId, (string)dto.Not!),
            _ => static (_) => false,
        };

    private static Func<IStateCache, bool> IsCondition(Guid sensorId, float value) =>
        (stateCache) =>
            stateCache.TryGetSensorLastReading(sensorId, out var reading)
            && reading.FloatValue == value;

    private static Func<IStateCache, bool> IsCondition(Guid sensorId, int value) =>
        (stateCache) =>
            stateCache.TryGetSensorLastReading(sensorId, out var reading)
            && reading.IntValue == value;

    private static Func<IStateCache, bool> IsCondition(Guid sensorId, bool value) =>
        (stateCache) =>
            stateCache.TryGetSensorLastReading(sensorId, out var reading)
            && reading.BoolValue == value;

    private static Func<IStateCache, bool> IsCondition(Guid sensorId, string value) =>
        (stateCache) =>
            stateCache.TryGetSensorLastReading(sensorId, out var reading)
            && reading.StringValue == value;

    private static Func<IStateCache, bool> NotCondition(Guid sensorId, float value) =>
        (stateCache) =>
            stateCache.TryGetSensorLastReading(sensorId, out var reading)
            && reading.FloatValue != value;

    private static Func<IStateCache, bool> NotCondition(Guid sensorId, int value) =>
        (stateCache) =>
            stateCache.TryGetSensorLastReading(sensorId, out var reading)
            && reading.IntValue != value;

    private static Func<IStateCache, bool> NotCondition(Guid sensorId, bool value) =>
        (stateCache) =>
            stateCache.TryGetSensorLastReading(sensorId, out var reading)
            && reading.BoolValue != value;

    private static Func<IStateCache, bool> NotCondition(Guid sensorId, string value) =>
        (stateCache) =>
            stateCache.TryGetSensorLastReading(sensorId, out var reading)
            && reading.StringValue != value;

    private static Func<IStateCache, bool> CompileWithLimit(
        Models.Sensor sensor,
        SensorConditionDto dto
    ) =>
        (sensor.ValueType, dto.Above, dto.Below) switch
        {
            (SensorValueType.Float, { } above, { } below) => LimitAboveBelowCondition(
                sensor.SensorId,
                Convert.ToSingle(above),
                Convert.ToSingle(below)
            ),
            (SensorValueType.Float, { } above, null) => LimitAboveCondition(
                sensor.SensorId,
                Convert.ToSingle(above)
            ),
            (SensorValueType.Float, null, { } below) => LimitBelowCondition(
                sensor.SensorId,
                Convert.ToSingle(below)
            ),
            (SensorValueType.Int, { } above, { } below) => LimitAboveBelowCondition(
                sensor.SensorId,
                (int)above,
                (int)below
            ),
            (SensorValueType.Int, { } above, null) => LimitAboveCondition(
                sensor.SensorId,
                (int)above
            ),
            (SensorValueType.Int, null, { } below) => LimitBelowCondition(
                sensor.SensorId,
                (int)below
            ),
            _ => static (_) => false,
        };

    private static Func<IStateCache, bool> LimitAboveBelowCondition(
        Guid sensorId,
        float above,
        float below
    ) =>
        (stateCache) =>
            stateCache.TryGetSensorLastReading(sensorId, out var reading)
            && reading.FloatValue >= above
            && reading.FloatValue < below;

    private static Func<IStateCache, bool> LimitAboveCondition(Guid sensorId, float above) =>
        (stateCache) =>
            stateCache.TryGetSensorLastReading(sensorId, out var reading)
            && reading.FloatValue >= above;

    private static Func<IStateCache, bool> LimitBelowCondition(Guid sensorId, float below) =>
        (stateCache) =>
            stateCache.TryGetSensorLastReading(sensorId, out var reading)
            && reading.FloatValue < below;

    private static Func<IStateCache, bool> LimitAboveBelowCondition(
        Guid sensorId,
        int above,
        int below
    ) =>
        (stateCache) =>
            stateCache.TryGetSensorLastReading(sensorId, out var reading)
            && reading.IntValue >= above
            && reading.IntValue < below;

    private static Func<IStateCache, bool> LimitAboveCondition(Guid sensorId, int above) =>
        (stateCache) =>
            stateCache.TryGetSensorLastReading(sensorId, out var reading)
            && reading.IntValue >= above;

    private static Func<IStateCache, bool> LimitBelowCondition(Guid sensorId, int below) =>
        (stateCache) =>
            stateCache.TryGetSensorLastReading(sensorId, out var reading)
            && reading.IntValue < below;
}
