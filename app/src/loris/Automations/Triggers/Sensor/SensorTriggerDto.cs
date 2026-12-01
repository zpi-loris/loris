using System.Text.Json.Serialization;
using Loris.Data;
using Loris.Json;
using Loris.Models;
using Microsoft.EntityFrameworkCore;

namespace Loris.Automations.Triggers.Sensor;

public record SensorTriggerDto : SensorBlockBase, ITriggerDto
{
    public bool Changed { get; init; } = false;

    // SENSOR CROSSED
    [JsonOneOfTypes(typeof(int), typeof(float))]
    public object? Crossed { get; init; }
    public bool TopBottom { get; init; } = false;

    // SENSOR CHANGED ABOVE
    [JsonOneOfTypes(typeof(int), typeof(float))]
    public object? Above { get; init; }

    // SENSOR CHANGED BELOW
    [JsonOneOfTypes(typeof(int), typeof(float))]
    public object? Below { get; init; }

    // SENSOR CHANGED TO VALUE
    [JsonOneOfTypes(typeof(bool), typeof(int), typeof(float), typeof(string))]
    public object? Value { get; init; }

    [JsonIgnore]
    public string ServiceKey => Discriminator;
    public const string Discriminator = "sensor";
}
