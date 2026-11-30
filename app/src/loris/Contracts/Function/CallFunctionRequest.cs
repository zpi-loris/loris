using Loris.Json;

namespace Loris.Contracts.Function;

public record CallFunctionRequest
{
    [JsonOneOfTypes(typeof(bool), typeof(int), typeof(float), typeof(string))]
    public required object Arg { get; init; }
}
