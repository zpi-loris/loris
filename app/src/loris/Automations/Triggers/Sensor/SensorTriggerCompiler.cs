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

    // possible configrations are:
    // sensor crossed
    // sensor value
    // sensor above
    // sensor below
    // sensor above below (this needs to have verified range)
    // none of the above; true (this means that we trigger on every update)

    protected override async Task<BlockValidationResult> ValidateAsync(
        SensorTriggerDto dto,
        CancellationToken cancellationToken
    )
    {
        var errors = new List<BlockError>();

        if (
            !(
                dto.Crossed is not null // sensor crossed
                ^ dto.Value is not null // sensor on value
                ^ (dto.Below is not null || dto.Above is not null) // sensor below and/or above
                ^ (
                    dto.Crossed is null
                    && dto.Value is null
                    && dto.Below is null
                    && dto.Above is null
                ) // none specified - sensor new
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
                            nameof(dto.Crossed),
                            nameof(dto.Value),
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

        var device = await dto.GetDeviceAsync(_ctxFactory, cancellationToken);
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

        var sensor = await dto.GetSensorAsync(_ctxFactory, cancellationToken);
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

        // no value specified - on new Value
        return BlockValidationResult.Success(
            new Dictionary<string, object>
            {
                { SENSOR, sensor },
                { SENSOR_TRIGGER_TYPE, TriggerType.OnNew },
            }
        );
    }

    protected override (IEvent Event, Func<IEventMessage, bool> Filter) Compile(
        SensorTriggerDto dto,
        LookupContext? lookup
    )
    {
        var sensor = lookup!.Get<Models.Sensor>(SENSOR);
        var triggerType = lookup!.Get<TriggerType>(SENSOR_TRIGGER_TYPE);

        IEvent sensorEvent = new SensorEvent(sensor.SensorId);

        var triggerFilter = triggerType switch
        {
            TriggerType.OnCrossed => CompileOnCrossedFilter(sensor, dto),
            TriggerType.OnValue => CompileOnValueFilter(sensor, dto),
            TriggerType.OnNewWithLimit => CompileOnNewWithLimitFilter(sensor, dto),
            TriggerType.OnNew => CompileOnNewFilter(sensor, dto),
            _ => throw new NotImplementedException(),
        };

        return (sensorEvent, triggerFilter);
    }

    // ==========================================================================
    // SENSOR CROSSED
    // ==========================================================================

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
            (SensorValueType.Float, _) => true,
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

    private static Func<IEventMessage, bool> CompileOnCrossedFilter(
        Models.Sensor sensor,
        SensorTriggerDto dto
    ) =>
        sensor.ValueType switch
        {
            SensorValueType.Float => CrossedFilter(Convert.ToSingle(dto.Crossed), dto.TopBottom),
            SensorValueType.Int => CrossedFilter((int)dto.Crossed!, dto.TopBottom),
            _ => static (_) => false,
        };

    private static Func<IEventMessage, bool> CrossedFilter(float threshold, bool topBottom) =>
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

    private static Func<IEventMessage, bool> CrossedFilter(int threshold, bool topBottom) =>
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

    // ==========================================================================
    // SENSOR ON VALUE
    // ==========================================================================

    private static BlockValidationResult ValidateOnValue(Models.Sensor sensor, SensorTriggerDto dto)
    {
        var isValidValue = (sensor.ValueType, dto.Value) switch
        {
            (SensorValueType.Float, float) => true,
            (SensorValueType.Float, int) => true,
            (SensorValueType.Int, int) => true,
            (SensorValueType.Bool, bool) => true,
            (SensorValueType.Text, string) => true,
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
                { SENSOR_TRIGGER_TYPE, TriggerType.OnValue },
            }
        );
    }

    private static Func<IEventMessage, bool> CompileOnValueFilter(
        Models.Sensor sensor,
        SensorTriggerDto dto
    ) =>
        sensor.ValueType switch
        {
            SensorValueType.Float => ValueFilter(Convert.ToSingle(dto.Value), dto.Changed),
            SensorValueType.Int => ValueFilter((int)dto.Value!, dto.Changed),
            SensorValueType.Bool => ValueFilter((bool)dto.Value!, dto.Changed),
            SensorValueType.Text => ValueFilter((string)dto.Value!, dto.Changed),
            _ => static (_) => false,
        };

    private static Func<IEventMessage, bool> ValueFilter(float value, bool changed) =>
        (ival) =>
        {
            if (ival is not SensorEventMessage { Previous: var prev, Current: var curr })
                return false;
            if (changed && (prev is null || prev.FloatVal == curr.FloatVal))
                return false;
            if (curr.FloatVal != value)
                return false;

            return true;
        };

    private static Func<IEventMessage, bool> ValueFilter(int value, bool changed) =>
        (ival) =>
        {
            if (ival is not SensorEventMessage { Previous: var prev, Current: var curr })
                return false;
            if (changed && (prev is null || prev.IntVal == curr.IntVal))
                return false;
            if (curr.IntVal != value)
                return false;

            return true;
        };

    private static Func<IEventMessage, bool> ValueFilter(bool value, bool changed) =>
        (ival) =>
        {
            if (ival is not SensorEventMessage { Previous: var prev, Current: var curr })
                return false;
            if (changed && (prev is null || prev.BoolVal == curr.BoolVal))
                return false;
            if (curr.BoolVal != value)
                return false;

            return true;
        };

    private static Func<IEventMessage, bool> ValueFilter(string value, bool changed) =>
        (ival) =>
        {
            if (ival is not SensorEventMessage { Previous: var prev, Current: var curr })
                return false;
            if (changed && (prev is null || prev.StrVal == curr.StrVal))
                return false;
            if (curr.StrVal != value)
                return false;

            return true;
        };

    // ==========================================================================
    // SENSOR ON NEW BELOW/ABOVE
    // ==========================================================================

    private static BlockValidationResult ValidateOnNewWithLimit(
        Models.Sensor sensor,
        SensorTriggerDto dto
    )
    {
        var errors = new List<BlockError>();
        var isSupported = sensor.ValueType switch
        {
            SensorValueType.Float => true,
            SensorValueType.Int => true,
            _ => false,
        };

        if (!isSupported)
        {
            errors.Add(
                new BlockError(
                    nameof(dto.SensorName),
                    dto.SensorName,
                    $"Sensor of type {sensor.ValueType} does not support below/above limiting"
                )
            );
        }

        if (
            dto.Above is not null
            && dto.Below is not null
            && Convert.ToSingle(dto.Above) >= Convert.ToSingle(dto.Below)
        )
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
                { SENSOR_TRIGGER_TYPE, TriggerType.OnNewWithLimit },
            }
        );
    }

    private static Func<IEventMessage, bool> CompileOnNewWithLimitFilter(
        Models.Sensor sensor,
        SensorTriggerDto dto
    ) =>
        (sensor.ValueType, dto.Above, dto.Below) switch
        {
            (SensorValueType.Float, { } above, { } below) => LimitAboveBelowFilter(
                Convert.ToSingle(above),
                Convert.ToSingle(below),
                dto.Changed
            ),
            (SensorValueType.Float, { } above, null) => LimitAboveFilter(
                Convert.ToSingle(above),
                dto.Changed
            ),
            (SensorValueType.Float, null, { } below) => LimitBelowFilter(
                Convert.ToSingle(below),
                dto.Changed
            ),
            (SensorValueType.Int, { } above, { } below) => LimitAboveBelowFilter(
                (int)above,
                (int)below,
                dto.Changed
            ),
            (SensorValueType.Int, { } above, null) => LimitAboveFilter((int)above, dto.Changed),
            (SensorValueType.Int, null, { } below) => LimitBelowFilter((int)below, dto.Changed),
            _ => static (_) => false,
        };

    private static Func<IEventMessage, bool> LimitAboveBelowFilter(
        float above,
        float below,
        bool changed
    ) =>
        (ival) =>
        {
            if (ival is not SensorEventMessage { Previous: var prev, Current: var curr })
                return false;
            if (changed && (prev is null || prev.FloatVal == curr.FloatVal))
                return false;
            if (curr.FloatVal < above || curr.FloatVal >= below)
                return false;

            return true;
        };

    private static Func<IEventMessage, bool> LimitAboveFilter(float above, bool changed) =>
        (ival) =>
        {
            if (ival is not SensorEventMessage { Previous: var prev, Current: var curr })
                return false;
            if (changed && (prev is null || prev.FloatVal == curr.FloatVal))
                return false;
            if (curr.FloatVal < above)
                return false;

            return true;
        };

    private static Func<IEventMessage, bool> LimitBelowFilter(float below, bool changed) =>
        (ival) =>
        {
            if (ival is not SensorEventMessage { Previous: var prev, Current: var curr })
                return false;
            if (changed && (prev is null || prev.FloatVal == curr.FloatVal))
                return false;
            if (curr.FloatVal >= below)
                return false;

            return true;
        };

    private static Func<IEventMessage, bool> LimitAboveBelowFilter(
        int above,
        int below,
        bool changed
    ) =>
        (ival) =>
        {
            if (ival is not SensorEventMessage { Previous: var prev, Current: var curr })
                return false;
            if (changed && (prev is null || prev.IntVal == curr.IntVal))
                return false;
            if (curr.IntVal < above || curr.IntVal >= below)
                return false;

            return true;
        };

    private static Func<IEventMessage, bool> LimitAboveFilter(int above, bool changed) =>
        (ival) =>
        {
            if (ival is not SensorEventMessage { Previous: var prev, Current: var curr })
                return false;
            if (changed && (prev is null || prev.IntVal == curr.IntVal))
                return false;
            if (curr.IntVal < above)
                return false;

            return true;
        };

    private static Func<IEventMessage, bool> LimitBelowFilter(int below, bool changed) =>
        (ival) =>
        {
            if (ival is not SensorEventMessage { Previous: var prev, Current: var curr })
                return false;
            if (changed && (prev is null || prev.IntVal == curr.IntVal))
                return false;
            if (curr.IntVal >= below)
                return false;

            return true;
        };

    // ==========================================================================
    // SENSOR ON NEW
    // ==========================================================================

    private static Func<IEventMessage, bool> CompileOnNewFilter(
        Models.Sensor sensor,
        SensorTriggerDto dto
    ) =>
        sensor.ValueType switch
        {
            SensorValueType.Float => NewFloatFilter(dto.Changed),
            SensorValueType.Int => NewIntFilter(dto.Changed),
            SensorValueType.Bool => NewBoolFilter(dto.Changed),
            SensorValueType.Text => NewStringFilter(dto.Changed),
            _ => static (_) => false,
        };

    private static Func<IEventMessage, bool> NewFloatFilter(bool changed) =>
        (ival) =>
        {
            if (ival is not SensorEventMessage { Previous: var prev, Current: var curr })
                return false;
            if (changed && (prev is null || prev.FloatVal == curr.FloatVal))
                return false;

            return true;
        };

    private static Func<IEventMessage, bool> NewIntFilter(bool changed) =>
        (ival) =>
        {
            if (ival is not SensorEventMessage { Previous: var prev, Current: var curr })
                return false;
            if (changed && (prev is null || prev.IntVal == curr.IntVal))
                return false;

            return true;
        };

    private static Func<IEventMessage, bool> NewBoolFilter(bool changed) =>
        (ival) =>
        {
            if (ival is not SensorEventMessage { Previous: var prev, Current: var curr })
                return false;
            if (changed && (prev is null || prev.BoolVal == curr.BoolVal))
                return false;

            return true;
        };

    private static Func<IEventMessage, bool> NewStringFilter(bool changed) =>
        (ival) =>
        {
            if (ival is not SensorEventMessage { Previous: var prev, Current: var curr })
                return false;
            if (changed && (prev is null || prev.StrVal == curr.StrVal))
                return false;

            return true;
        };
}
