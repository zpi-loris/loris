using Loris.Json;

namespace Loris.Contracts.Sensor;

public record SensorReadingAverageResponse()
{
    public DateTime Time { get; set; }

    [JsonOneOfTypes(typeof(int), typeof(float))]
    public object Average { get; set; } = null!;

    [JsonOneOfTypes(typeof(int), typeof(float))]
    public object Min { get; set; } = null!;

    [JsonOneOfTypes(typeof(int), typeof(float))]
    public object Max { get; set; } = null!;

    public int Count { get; set; }
}
