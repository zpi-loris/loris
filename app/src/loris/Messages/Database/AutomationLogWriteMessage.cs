using Loris.Results;

namespace Loris.Messages.Database;

public record AutomationLogWriteMessage : IDbWriteMessage
{
    public required Guid AutomationId { get; init; }
    public required int TriggerKey { get; init; }
    public required Dictionary<int, bool> ConditionsMet { get; init; }
    public required Dictionary<int, Result>? ActionsResults { get; init; }
    public DateTime Time { get; init; } = DateTime.UtcNow;
}
