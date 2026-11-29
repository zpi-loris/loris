namespace Loris.Automations;

/// <summary>
/// Use this interface, if you want to use device's function in an automation.<br/>
/// This way we can track the automations that reference a device, and react to:<br/>
///
/// - device renaming<br/>
/// - device disconnection<br/>
/// </summary>
public interface IDeviceFunctionBlockDto
{
    public string DeviceFriendlyName { get; init; }
    public string FunctionName { get; init; }
}
