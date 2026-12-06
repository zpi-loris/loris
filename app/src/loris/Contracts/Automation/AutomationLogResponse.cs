using System.Text.Json;
using Loris.Automations.Actions;
using Loris.Automations.Conditions;
using Loris.Automations.Triggers;
using Loris.Json.Extensions;
using Loris.Models;

namespace Loris.Contracts.Automation;

public record AutomationLogResponse
{
    public ITriggerDto Trigger { get; set; } = null!;

    public DateTime Time { get; set; }

    public List<MetConditionResponse> MetConditions { get; set; } = null!;

    public IActionDto Action { get; set; } = null!;

    public bool Succeed { get; set; }

    public string? Error { get; set; }

    // HELPERS

    public static AutomationLogResponse FromModel(
        AutomationLog model,
        JsonSerializerOptions options
    )
    {
        var response = new AutomationLogResponse
        {
            Trigger = model.Trigger.FromDbJson<ITriggerDto>(options),
            Time = model.Time,
            MetConditions = model
                .MetConditions.Select(mc => new MetConditionResponse
                {
                    Condition = mc.Condition.FromDbJson<IConditionDto>(options),
                    Met = mc.Met,
                })
                .ToList(),
            Action = model.Action.FromDbJson<IActionDto>(options),
            Succeed = model.Succeed,
            Error = model.Error,
        };

        return response;
    }
}

public record MetConditionResponse
{
    public required IConditionDto Condition { get; init; }
    public required bool Met { get; init; }
}
