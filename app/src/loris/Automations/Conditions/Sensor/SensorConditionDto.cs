using System.Text.Json.Serialization;
using Loris.Json;

namespace Loris.Automations.Conditions.Sensor;

public record SensorConditionDto : IConditionDto, IDeviceSensorBlockDto
{
    [JsonPropertyName("device")]
    public required string DeviceFriendlyName { get; init; }

    [JsonPropertyName("sensor")]
    public required string SensorName { get; init; }

    [JsonOneOfTypes(typeof(bool), typeof(int), typeof(float), typeof(string))]
    public object? Is { get; init; }

    [JsonOneOfTypes(typeof(int), typeof(float))]
    public object? Above { get; init; }

    [JsonOneOfTypes(typeof(int), typeof(float))]
    public object? Below { get; init; }

    [JsonIgnore]
    public string ServiceKey => Discriminator;
    public const string Discriminator = "sensor";
};
