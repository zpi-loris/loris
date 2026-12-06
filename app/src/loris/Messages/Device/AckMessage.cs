using Loris.Models;

namespace Loris.Messages.Device;

public record AckMessage : IDeviceMessage
{
    public required Guid QueueItemId { get; init; }
    public required DevEui DevEui { get; init; }
    public required bool Acknowledged { get; init; }
    public required DateTime DateTime { get; init; }
}
