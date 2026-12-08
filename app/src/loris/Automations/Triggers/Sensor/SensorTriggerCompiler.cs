using Loris.Data;
using Loris.Events;
using Loris.Messages.Event;
using Loris.Protocol;
using Microsoft.EntityFrameworkCore;
using static Loris.Automations.Helpers.Sensor;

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
        using var ctx = await _ctxFactory.CreateDbContextAsync(cancellationToken);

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
            return errors;

        if (dto.Crossed is not null)
            return ValidateOnCrossed(sensor, dto);

        if (dto.Value is not null)
            return ValidateOnValue(sensor, dto);

        if (dto.Above is not null || dto.Below is not null)
            return ValidateOnNewWithLimit(sensor, dto);

        // no value specified - on new Value
        return BlockValidationResult.Success(
            new Dictionary<string, object>
            {
                { SENSOR, sensor },
                { SENSOR_TRIGGER_TYPE, TriggerType.OnNew },
            }
        );
    }

    protected override (IEvent, TriggerFilterDelegate) Compile(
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
        var errors = new List<BlockError>();

        if (!IsNumeric(sensor))
        {
            errors.Add(
                new BlockError(
                    nameof(dto.SensorName),
                    dto.SensorName,
                    $"Sensor of type {sensor.ValueType} does not support threshold crossing"
                )
            );
        }

        if (!IsValueMatching(sensor, dto.Crossed))
        {
            errors.Add(
                new BlockError(
                    nameof(dto.Crossed),
                    dto.Crossed?.ToString() ?? "",
                    $"Sensor accepts values of type: {sensor.ValueType}"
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
                { SENSOR_TRIGGER_TYPE, TriggerType.OnCrossed },
            }
        );
    }

    private static TriggerFilterDelegate CompileOnCrossedFilter(
        Models.Sensor sensor,
        SensorTriggerDto dto
    )
    {
        return sensor.ValueType switch
        {
            SensorValueType.Float => CrossedFilter(
                Convert.ToSingle(dto.Crossed),
                dto.TopBottom ?? false
            ),
            SensorValueType.Int => CrossedFilter((int)dto.Crossed!, dto.TopBottom ?? false),
            _ => static (_) => false,
        };
    }

    private static TriggerFilterDelegate CrossedFilter(float threshold, bool topBottom) =>
        (ival) =>
        {
            if (ival is not SensorEventMessage { Previous: { } prev, Current: var curr })
                return false;

            return topBottom
                ? prev.FloatVal >= threshold && curr.FloatVal < threshold
                : prev.FloatVal <= threshold && curr.FloatVal > threshold;
        };

    private static TriggerFilterDelegate CrossedFilter(int threshold, bool topBottom) =>
        (ival) =>
        {
            if (ival is not SensorEventMessage { Previous: { } prev, Current: var curr })
                return false;

            return topBottom
                ? prev.IntVal >= threshold && curr.IntVal < threshold
                : prev.IntVal <= threshold && curr.IntVal > threshold;
        };

    // ==========================================================================
    // SENSOR ON VALUE
    // ==========================================================================

    private static BlockValidationResult ValidateOnValue(Models.Sensor sensor, SensorTriggerDto dto)
    {
        if (!IsValueMatching(sensor, dto.Value))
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

    private static TriggerFilterDelegate CompileOnValueFilter(
        Models.Sensor sensor,
        SensorTriggerDto dto
    ) =>
        sensor.ValueType switch
        {
            SensorValueType.Float => ValueFilter(Convert.ToSingle(dto.Value), dto.Changed ?? false),
            SensorValueType.Int => ValueFilter((int)dto.Value!, dto.Changed ?? false),
            SensorValueType.Bool => ValueFilter((bool)dto.Value!, dto.Changed ?? false),
            SensorValueType.Text => ValueFilter((string)dto.Value!, dto.Changed ?? false),
            _ => static (_) => false,
        };

    private static TriggerFilterDelegate ValueFilter(float value, bool changed) =>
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

    private static TriggerFilterDelegate ValueFilter(int value, bool changed) =>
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

    private static TriggerFilterDelegate ValueFilter(bool value, bool changed) =>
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

    private static TriggerFilterDelegate ValueFilter(string value, bool changed) =>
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

        if (!IsValidInterval(dto.Below, dto.Above))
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

    private static TriggerFilterDelegate CompileOnNewWithLimitFilter(
        Models.Sensor sensor,
        SensorTriggerDto dto
    ) =>
        (sensor.ValueType, dto.Above, dto.Below) switch
        {
            (SensorValueType.Float, { } above, { } below) => LimitAboveBelowFilter(
                Convert.ToSingle(above),
                Convert.ToSingle(below),
                dto.Changed ?? false
            ),
            (SensorValueType.Float, { } above, null) => LimitAboveFilter(
                Convert.ToSingle(above),
                dto.Changed ?? false
            ),
            (SensorValueType.Float, null, { } below) => LimitBelowFilter(
                Convert.ToSingle(below),
                dto.Changed ?? false
            ),
            (SensorValueType.Int, { } above, { } below) => LimitAboveBelowFilter(
                (int)above,
                (int)below,
                dto.Changed ?? false
            ),
            (SensorValueType.Int, { } above, null) => LimitAboveFilter(
                (int)above,
                dto.Changed ?? false
            ),
            (SensorValueType.Int, null, { } below) => LimitBelowFilter(
                (int)below,
                dto.Changed ?? false
            ),
            _ => static (_) => false,
        };

    private static TriggerFilterDelegate LimitAboveBelowFilter(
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

    private static TriggerFilterDelegate LimitAboveFilter(float above, bool changed) =>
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

    private static TriggerFilterDelegate LimitBelowFilter(float below, bool changed) =>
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

    private static TriggerFilterDelegate LimitAboveBelowFilter(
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

    private static TriggerFilterDelegate LimitAboveFilter(int above, bool changed) =>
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

    private static TriggerFilterDelegate LimitBelowFilter(int below, bool changed) =>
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

    private static TriggerFilterDelegate CompileOnNewFilter(
        Models.Sensor sensor,
        SensorTriggerDto dto
    ) =>
        sensor.ValueType switch
        {
            SensorValueType.Float => NewFloatFilter(dto.Changed ?? false),
            SensorValueType.Int => NewIntFilter(dto.Changed ?? false),
            SensorValueType.Bool => NewBoolFilter(dto.Changed ?? false),
            SensorValueType.Text => NewStringFilter(dto.Changed ?? false),
            _ => static (_) => false,
        };

    private static TriggerFilterDelegate NewFloatFilter(bool changed) =>
        (ival) =>
        {
            if (ival is not SensorEventMessage { Previous: var prev, Current: var curr })
                return false;
            if (changed && (prev is null || prev.FloatVal == curr.FloatVal))
                return false;

            return true;
        };

    private static TriggerFilterDelegate NewIntFilter(bool changed) =>
        (ival) =>
        {
            if (ival is not SensorEventMessage { Previous: var prev, Current: var curr })
                return false;
            if (changed && (prev is null || prev.IntVal == curr.IntVal))
                return false;

            return true;
        };

    private static TriggerFilterDelegate NewBoolFilter(bool changed) =>
        (ival) =>
        {
            if (ival is not SensorEventMessage { Previous: var prev, Current: var curr })
                return false;
            if (changed && (prev is null || prev.BoolVal == curr.BoolVal))
                return false;

            return true;
        };

    private static TriggerFilterDelegate NewStringFilter(bool changed) =>
        (ival) =>
        {
            if (ival is not SensorEventMessage { Previous: var prev, Current: var curr })
                return false;
            if (changed && (prev is null || prev.StrVal == curr.StrVal))
                return false;

            return true;
        };
}
