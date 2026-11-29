using System.Text.Json.Serialization;
using Loris.Json;

namespace Loris.Automations.Triggers.SensorCrossed;

public record SensorCrossedTriggerDto : ITriggerDto, IDeviceSensorBlockDto
{
    [JsonPropertyName("device")]
    public required string DeviceFriendlyName { get; init; }

    [JsonPropertyName("sensor")]
    public required string SensorName { get; init; }

    [JsonOneOfTypes(typeof(int), typeof(float))]
    public required object Value { get; init; }

    public bool TopBottom { get; init; } = false;

    [JsonIgnore]
    public string ServiceKey => Discriminator;
    public const string Discriminator = "sensor-crossed";
}
