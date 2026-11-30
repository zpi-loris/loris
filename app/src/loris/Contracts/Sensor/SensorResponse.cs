using Loris.Protocol;

namespace Loris.Contracts.Sensor;

public record SensorResponse
{
    public Guid SensorId { get; init; }
    public int DeviceSensorId { get; init; }
    public string Name { get; init; } = null!;
    public string Description { get; init; } = null!;
    public SensorValueType ValueType { get; init; }
    public SensorSemantics Semantics { get; init; }
    public string? Unit { get; init; }

    public static SensorResponse FromModel(Models.Sensor sensor)
    {
        return new SensorResponse
        {
            SensorId = sensor.SensorId,
            DeviceSensorId = sensor.DeviceSensorId,
            Name = sensor.Name,
            Description = sensor.Description,
            ValueType = sensor.ValueType,
            Semantics = sensor.Semantics,
            Unit = sensor.Unit,
        };
    }
}
