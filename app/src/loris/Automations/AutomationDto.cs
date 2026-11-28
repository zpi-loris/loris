using System.Text.Json;
using Loris.Automations.Actions;
using Loris.Automations.Conditions;
using Loris.Automations.Triggers;
using Loris.Models;

namespace Loris.Automations;

public record AutomationDto(
    Guid Id,
    string Name,
    IReadOnlyList<ITriggerDto> Triggers,
    IReadOnlyList<IConditionDto> Conditions,
    IReadOnlyList<IActionDto> Actions
)
{
    public static AutomationDto FromModel(Automation model, JsonSerializerOptions options)
    {
        return new AutomationDto(
            model.AutomationId,
            model.Name,
            JsonSerializer.Deserialize<ITriggerDto[]>(model.Triggers, options)!,
            JsonSerializer.Deserialize<IConditionDto[]>(model.Conditions, options)!,
            JsonSerializer.Deserialize<IActionDto[]>(model.Actions, options)!
        );
    }
}
