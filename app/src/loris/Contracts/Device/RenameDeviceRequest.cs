namespace Loris.Contracts.Device;

public record RenameDeviceRequest
{
    public required string NewFriendlyName { get; init; }
}
