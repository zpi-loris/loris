using System.Text.Json;

namespace Loris.Models;

public class AutomationLog
{
    /// <summary>
    /// This is an entity id, not a reference to any automation
    /// </summary>
    public Guid Id { get; set; }

    public string Trigger { get; set; } = null!;

    public DateTime Time { get; set; }

    public List<MetCondition> MetConditions { get; set; } = null!;

    public string Action { get; set; } = null!;

    public bool Succeed { get; set; }

    public string? Error { get; set; }
}

public record MetCondition
{
    public required string Condition { get; init; }
    public required bool Met { get; init; }
}
