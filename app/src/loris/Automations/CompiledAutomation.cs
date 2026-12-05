using Loris.Automations.Actions;
using Loris.Automations.Conditions;
using Loris.Automations.Triggers;
using Loris.Events;

namespace Loris.Automations;

public record CompiledAutomation()
{
    public required Guid AutomationId { get; init; }
    public required string Name { get; init; }
    public required IEvent Trigger { get; init; }
    public required TriggerFilterDelegate TriggerFilter { get; init; }
    public required int TriggerKey { get; init; }
    public required IReadOnlyList<KeyValuePair<int, ConditionDelegate>> Conditions { get; init; }
    public required IReadOnlyList<KeyValuePair<int, ActionDelegate>> Actions { get; init; }

    public static CompiledAutomation FromCompiledRule(
        AutomationDto rule,
        (IEvent trigger, TriggerFilterDelegate triggerFilter) compiledTrigger,
        int triggeryKey,
        IEnumerable<ConditionDelegate> compiledConditions,
        IEnumerable<ActionDelegate> compiledActions
    ) =>
        new()
        {
            AutomationId = rule.Id,
            Name = rule.Name,
            Trigger = compiledTrigger.trigger,
            TriggerFilter = compiledTrigger.triggerFilter,
            TriggerKey = triggeryKey,
            Conditions = compiledConditions
                .Select((condition, i) => KeyValuePair.Create(i, condition))
                .ToList(),
            Actions = compiledActions
                .Select((action, i) => KeyValuePair.Create(i, action))
                .ToList(),
        };
}
