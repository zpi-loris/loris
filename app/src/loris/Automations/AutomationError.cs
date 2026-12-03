namespace Loris.Automations;

/// <summary>
/// Holds the automation error, and points to the automation using AutomationId<br/>
/// and the automation name
/// </summary>
public record AutomationError(
    Guid Id,
    string Name,
    string Pointer,
    string Value,
    string Details
) { }
