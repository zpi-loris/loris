using Loris.Data;
using Loris.Events;
using Loris.Messages.Event;
using Loris.Protocol;
using Microsoft.EntityFrameworkCore;

namespace Loris.Automations.Triggers.Sensor;

public class SensorTriggerCompiler(IDbContextFactory<LorisDbContext> ctxFactory)
    : TriggerCompilerBase<SensorTriggerDto>
{
    private readonly IDbContextFactory<LorisDbContext> _ctxFactory = ctxFactory;

    // lookups
    private const string SENSOR = "Sensor";
    private const string SENSOR_TRIGGER_TYPE = "TriggerType";

    private enum TriggerType
    {
        OnCrossed,
        OnValue,
        OnNewWithLimit,
        OnNew,
    }

    protected override async Task<BlockValidationResult> ValidateAsync(
        SensorTriggerDto dto,
        CancellationToken cancellationToken
    )
    {
        // The possible configrations are:
        // sensor crossed
        // sensor value
        // sensor above
        // sensor below
        // sensor above below (this needs to have verified range)
        // none of the above; true (this means that we trigger on every update)
        if (
            dto.Crossed is not null
            ^ dto.Value is not null
            ^ (dto.Below is not null || dto.Above is not null)
            ^ true
        )
        {
            var device = await dto.GetDeviceAsync(_ctxFactory, cancellationToken);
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

            var sensor = await dto.GetSensorAsync(_ctxFactory, cancellationToken);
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

            if (dto.Crossed is not null)
            {
                return ValidateOnCrossed(sensor, dto);
            }
            if (dto.Value is not null)
            {
                return ValidateOnValue(sensor, dto);
            }
            if (dto.Above is not null || dto.Below is not null)
            {
                return ValidateOnNewWithLimit(sensor, dto);
            }
            return ValidateOnNew(sensor, dto);
        }

        // TODO: return information that only one of the defined types is supported
        throw new NotImplementedException();
    }

    private static BlockValidationResult ValidateOnCrossed(
        Models.Sensor sensor,
        SensorTriggerDto dto
    )
    {
        var isSupported = sensor.ValueType switch
        {
            SensorValueType.Float => true,
            SensorValueType.Int => true,
            _ => false,
        };

        if (!isSupported)
        {
            return BlockValidationResult.Failure([
                new BlockError(
                    nameof(dto.SensorName),
                    dto.SensorName,
                    $"Sensor of type {sensor.ValueType} does not support threshold crossing"
                ),
            ]);
        }

        var isValidValue = (sensor.ValueType, dto.Crossed) switch
        {
            // float accepts int and float value types
            (SensorValueType.Float, _) => true,
            // int must be strictly int
            (SensorValueType.Int, int) => true,
            _ => false,
        };

        if (!isValidValue)
        {
            return BlockValidationResult.Failure([
                new BlockError(
                    nameof(dto.Crossed),
                    dto.Crossed?.ToString() ?? "",
                    $"Sensor accepts values of type: {sensor.ValueType}"
                ),
            ]);
        }

        return BlockValidationResult.Success(
            new Dictionary<string, object>
            {
                { SENSOR, sensor },
                { SENSOR_TRIGGER_TYPE, TriggerType.OnCrossed },
            }
        );
    }

    private static BlockValidationResult ValidateOnValue(Models.Sensor sensor, SensorTriggerDto dto)
    {
        throw new NotImplementedException();
    }

    private static BlockValidationResult ValidateOnNewWithLimit(
        Models.Sensor sensor,
        SensorTriggerDto dto
    )
    {
        throw new NotImplementedException();
    }

    private static BlockValidationResult ValidateOnNew(Models.Sensor sensor, SensorTriggerDto dto)
    {
        throw new NotImplementedException();
    }

    protected override (IEvent Event, Func<IEventMessage, bool> Filter) Compile(
        SensorTriggerDto dto,
        LookupContext? lookup
    )
    {
        var sensor = lookup!.Get<Models.Sensor>(SENSOR);
        var triggerType = lookup!.Get<TriggerType>(SENSOR_TRIGGER_TYPE);

        return triggerType switch
        {
            TriggerType.OnCrossed => CompileCrossed(sensor, dto),
            TriggerType.OnValue => CompileCrossed(sensor, dto),
            TriggerType.OnNewWithLimit => CompileCrossed(sensor, dto),
            TriggerType.OnNew => CompileCrossed(sensor, dto),
            _ => throw new NotImplementedException(),
        };
    }

    private static (IEvent Event, Func<IEventMessage, bool> Filter) CompileCrossed(
        Models.Sensor sensor,
        SensorTriggerDto dto
    )
    {
        IEvent newEvent = new SensorEvent(sensor.SensorId);

        Func<IEventMessage, bool> filter = sensor.ValueType switch
        {
            // here we convert to flaot, from either float or int
            SensorValueType.Float => CreateFloatFilter(
                Convert.ToSingle(dto.Crossed),
                dto.TopBottom
            ),
            // here we are certain it is an int
            SensorValueType.Int => CreateIntFilter((int)dto.Crossed!, dto.TopBottom),
            _ => static (_) => false,
        };

        return (Event: newEvent, Filter: filter);
    }

    private static Func<IEventMessage, bool> CreateFloatFilter(float threshold, bool topBottom) =>
        (ival) =>
        {
            if (ival is not SensorEventMessage { Previous: { } prev, Current: var curr })
            {
                return false;
            }

            return topBottom
                ? prev.FloatVal >= threshold && curr.FloatVal < threshold
                : prev.FloatVal <= threshold && curr.FloatVal > threshold;
        };

    private static Func<IEventMessage, bool> CreateIntFilter(int threshold, bool topBottom) =>
        (ival) =>
        {
            if (ival is not SensorEventMessage { Previous: { } prev, Current: var curr })
            {
                return false;
            }

            return topBottom
                ? prev.IntVal >= threshold && curr.IntVal < threshold
                : prev.IntVal <= threshold && curr.IntVal > threshold;
        };
}
