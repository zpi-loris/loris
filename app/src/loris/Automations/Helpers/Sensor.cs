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

    public static bool IsValidInterval(object? below, object? above) =>
        above is null || below is null || Convert.ToSingle(above) < Convert.ToSingle(below);
}
