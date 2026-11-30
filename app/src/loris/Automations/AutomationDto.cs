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
        // override the options, because apparently postgres
        // is saving the json field in a random order, and polymorphic
        // deserialization need "$type" as the first field, otherwise it throws an exception
        var jsonOptions = new JsonSerializerOptions(options)
        {
            AllowOutOfOrderMetadataProperties = true,
        };

        return new AutomationDto(
            model.AutomationId,
            model.Name,
            JsonSerializer.Deserialize<ITriggerDto[]>(model.Triggers, jsonOptions)!,
            JsonSerializer.Deserialize<IConditionDto[]>(model.Conditions, jsonOptions)!,
            JsonSerializer.Deserialize<IActionDto[]>(model.Actions, jsonOptions)!
        );
    }
}
