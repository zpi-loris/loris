using Loris.Data;
using Loris.Models;
using Loris.Protocol;
using Microsoft.EntityFrameworkCore;

namespace Loris.Automations.Conditions.Sensor;

public class SensorConditionCompiler(IDbContextFactory<LorisDbContext> ctxFactory)
    : ConditionCompilerBase<SensorConditionDto>
{
    private readonly IDbContextFactory<LorisDbContext> _ctxFactory = ctxFactory;

    private const string SENSOR = "Sensor";

    protected override async Task<BlockValidationResult> ValidateAsync(
        SensorConditionDto dto,
        CancellationToken cancellationToken
    )
    {
        using var ctx = await _ctxFactory.CreateDbContextAsync(cancellationToken);

        var device = await ctx
            .Devices.Where(d => d.DeviceStatus == DeviceStatus.ACTIVE)
            .SingleOrDefaultAsync(d => d.FriendlyName == dto.DeviceFriendlyName, cancellationToken);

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

        var sensor = await ctx.Sensors.SingleOrDefaultAsync(
            s => s.DeviceId == device.DeviceId && s.Name == dto.SensorName,
            cancellationToken
        );

        if (sensor is null)
        {
            return BlockValidationResult.Failure([
                new BlockError(
                    nameof(dto.SensorName),
                    dto.SensorName,
                    $"[{dto.DeviceFriendlyName}] device does not have sensor called [{dto.SensorName}]"
                ),
            ]);
        }

        // We should only allow one from {Is, Above, Below}
        return (dto.Is, dto.Above, dto.Below) switch
        {
            (null, null, null) => SingleValueFailure(),
            (_, null, null) => ValidateIs(dto.Is, sensor),
            (null, _, null) => ValidateAboveOrBelow(nameof(dto.Above), dto.Above, sensor),
            (null, null, _) => ValidateAboveOrBelow(nameof(dto.Below), dto.Below, sensor),
            _ => SingleValueFailure(),
        };
    }

    private static BlockValidationResult SingleValueFailure() =>
        BlockValidationResult.Failure([
            new BlockError(
                "{"
                    + nameof(SensorConditionDto.Is)
                    + ","
                    + nameof(SensorConditionDto.Above)
                    + ","
                    + nameof(SensorConditionDto.Below)
                    + "}",
                "",
                $"You must specify exactly one from: {nameof(SensorConditionDto.Is)} or {nameof(SensorConditionDto.Above)} or {nameof(SensorConditionDto.Below)}"
            ),
        ]);

    private static BlockValidationResult ValidateIs(object value, Models.Sensor sensor)
    {
        var lookup = new Dictionary<string, object> { { SENSOR, sensor } };

        return (sensor.ValueType, value) switch
        {

            (SensorValueType.Float, float)
            or // or
            (SensorValueType.Float, int)
            or // or
            (SensorValueType.Int, int)
            or // or
            (SensorValueType.Bool, bool)
            or // or
            (SensorValueType.Text, string) => lookup,
            _ => BlockValidationResult.Failure([
                new BlockError(
                    nameof(SensorConditionDto.Is),
                    value.ToString() ?? "",
                    $"You must specify value of type: {sensor.ValueType} for sensor: {sensor.Name}"
                ),
            ]),
        };
    }

    private static BlockValidationResult ValidateAboveOrBelow(
        string field,
        object value,
        Models.Sensor sensor
    )
    {
        var errors = new List<BlockError>();

        if (sensor.ValueType != SensorValueType.Float && sensor.ValueType != SensorValueType.Int)
        {
            errors.Add(
                new BlockError(
                    field,
                    value.ToString() ?? "",
                    $"You can only use numeric sensors for {field} value"
                )
            );
        }

        switch (sensor.ValueType, value)
        {
            case (SensorValueType.Float, float):
            case (SensorValueType.Float, int):
            case (SensorValueType.Int, int):
                // these are only valid
                break;
            default:
                errors.Add(
                    new BlockError(
                        field,
                        value.ToString() ?? "",
                        $"You must specify value of type: {sensor.ValueType} for sensor: {sensor.Name}"
                    )
                );
                break;
        }

        if (errors.Count > 0)
        {
            return errors;
        }

        return new Dictionary<string, object> { { SENSOR, sensor } };
    }

    protected override Func<IStateCache, bool> Compile(
        SensorConditionDto dto,
        LookupContext? lookup
    )
    {
        var sensor = lookup!.Get<Models.Sensor>(SENSOR);

        return (dto.Is, dto.Above, dto.Below) switch
        {
            (null, null, null) => throw new InvalidOperationException(
                $"Compile called with invalid dto: {dto}"
            ),
            (_, null, null) => (state) =>
                CheckState(state, sensor.SensorId, sensor.ValueType, dto.Is),
            (null, _, null) => (state) =>
                CheckThreshold(state, sensor.SensorId, sensor.ValueType, dto.Above, above: true),
            (null, null, _) => (state) =>
                CheckThreshold(state, sensor.SensorId, sensor.ValueType, dto.Below, above: false),
            _ => throw new InvalidOperationException($"Compile called with invalid dto: {dto}"),
        };
    }

    private static bool CheckState(
        IStateCache state,
        Guid sensorId,
        SensorValueType type,
        object value
    )
    {
        if (state.TryGetSensorLastReading(sensorId, out var reading))
        {
            return type switch
            {
                SensorValueType.Float => reading.FloatValue == Convert.ToSingle(value),
                SensorValueType.Int => reading.IntValue == (int)value,
                SensorValueType.Bool => reading.BoolValue == (bool)value,
                SensorValueType.Text => reading.StringValue == (string)value,
                _ => false,
            };
        }
        return false;
    }

    private static bool CheckThreshold(
        IStateCache state,
        Guid sensorId,
        SensorValueType type,
        object value,
        bool above
    )
    {
        if (state.TryGetSensorLastReading(sensorId, out var reading))
        {
            return type switch
            {
                SensorValueType.Float => above
                    ? Convert.ToSingle(value) > reading.FloatValue
                    : Convert.ToSingle(value) < reading.FloatValue,
                SensorValueType.Int => above
                    ? (int)value > reading.IntValue
                    : (int)value < reading.IntValue,
                _ => false,
            };
        }
        return false;
    }
}
