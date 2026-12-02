using System.Text.Json.Serialization;
using Loris.Json;

namespace Loris.Automations.Conditions.Sensor;

public record SensorConditionDto : SensorBlockBase, IConditionDto
{
    [JsonOneOfTypes(typeof(bool), typeof(int), typeof(float), typeof(string))]
    public object? Is { get; init; }

    [JsonOneOfTypes(typeof(bool), typeof(int), typeof(float), typeof(string))]
    public object? Not { get; init; }

    [JsonOneOfTypes(typeof(int), typeof(float))]
    public object? Above { get; init; }

    [JsonOneOfTypes(typeof(int), typeof(float))]
    public object? Below { get; init; }

    [JsonIgnore]
    public string ServiceKey => Discriminator;
    public const string Discriminator = "sensor";
};
