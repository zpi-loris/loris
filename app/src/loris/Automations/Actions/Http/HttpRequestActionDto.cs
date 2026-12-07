using System.Text.Json.Serialization;

namespace Loris.Automations.Actions.Example;

public record HttpRequestActionDto : IActionDto
{
    public string? Get { get; init; }

    public string? Post { get; init; }

    public string? Put { get; init; }

    public string? Patch { get; init; }

    public string? Delete { get; init; }

    public string? Text { get; init; }

    public string? Json { get; init; }

    public HttpHeader[]? Headers { get; init; }

    [JsonIgnore]
    public string ServiceKey => Discriminator;
    public const string Discriminator = "http";
}

public record HttpHeader
{
    public required string Header { get; init; }
    public required string Value { get; init; }
}
