namespace Loris.Downlinks;

public class DownlinkSettings
{
    /// <summary>
    /// Specifies the number of retries to enqueue an un acknowledged downlink again
    /// </summary>
    public int RetryCount { get; set; } = 3;
}
