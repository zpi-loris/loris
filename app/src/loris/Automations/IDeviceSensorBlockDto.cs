namespace Loris.Automations;

/// <summary>
/// Use this interface, if you want to use device's sensor in an automation.<br/>
/// This way we can track the automations that reference a device, and react to:<br/>
///
/// - device renaming<br/>
/// - device disconnection<br/>
/// </summary>
public interface IDeviceSensorBlockDto
{
    public string DeviceFriendlyName { get; init; }
    public string SensorName { get; init; }
}
