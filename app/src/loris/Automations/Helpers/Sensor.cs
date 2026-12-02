using Loris.Protocol;

namespace Loris.Automations.Helpers;

public static class Sensor
{
    public static bool IsValueMatching(Models.Sensor sensor, object? value) =>
        (sensor.ValueType, value) switch
        {
            (SensorValueType.Float, float) => true,
            (SensorValueType.Float, int) => true,
            (SensorValueType.Int, int) => true,
            (SensorValueType.Bool, bool) => true,
            (SensorValueType.Text, string) => true,
            _ => false,
        };

    public static bool IsNumeric(Models.Sensor sensor) =>
        sensor.ValueType is SensorValueType.Float or SensorValueType.Int;

    public static bool IsValidInterval(Models.Sensor sensor, object? below, object? above) =>
        (sensor.ValueType, below, above) switch
        {
            (SensorValueType.Float, float v1, float v2) when v2 < v1 => true,
            (SensorValueType.Float, int v1, int v2) when v2 < v1 => true,
            (SensorValueType.Int, int v1, int v2) when v2 < v1 => true,
            _ => false,
        };

    public static bool IsValidInterval(object? below, object? above) =>
        above is not null
        && below is not null
        && Convert.ToSingle(above) >= Convert.ToSingle(below);
}
