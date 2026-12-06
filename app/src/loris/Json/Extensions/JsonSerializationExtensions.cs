using System.Text.Json;

namespace Loris.Json.Extensions;

public static class JsonSerializationExtensions
{
    private static JsonSerializerOptions? _cached;

    private static JsonSerializerOptions OverrideOptions(JsonSerializerOptions options)
    {
        _cached ??= new JsonSerializerOptions(options) { AllowOutOfOrderMetadataProperties = true };
        return _cached;
    }

    /// <summary>
    /// Deserialize JSON string to object of type T, allowing out-of-order metadata properties.
    /// </summary>
    public static T FromDbJson<T>(this string json, JsonSerializerOptions options)
    {
        return JsonSerializer.Deserialize<T>(json, OverrideOptions(options))
            ?? throw new InvalidOperationException(
                $"Failed to deserialize JSON to {typeof(T).Name}"
            );
    }
}
