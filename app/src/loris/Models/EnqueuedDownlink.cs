namespace Loris.Models;

public class EnqueuedDownlink
{
    public Guid QueueItemId { get; set; }

    public string Downlink { get; set; } = null!;

    public int Counter { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
