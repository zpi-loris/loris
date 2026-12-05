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
            model
                .DeserializeTriggers(options)
                .OrderBy(kv => kv.Key)
                .Select(kv => kv.Value)
                .ToList(),
            model
                .DeserializeConditions(options)
                .OrderBy(kv => kv.Key)
                .Select(kv => kv.Value)
                .ToList(),
            model.DeserializeActions(options).OrderBy(kv => kv.Key).Select(kv => kv.Value).ToList()
        );
    }

    public string KeySerializeTriggers(JsonSerializerOptions options) =>
        JsonSerializer.Serialize(
            Triggers.Select((trigger, i) => KeyValuePair.Create(i, trigger)),
            options
        );

    public string KeySerializeConditions(JsonSerializerOptions options) =>
        JsonSerializer.Serialize(
            Conditions.Select((cond, i) => KeyValuePair.Create(i, cond)),
            options
        );

    public string KeySerializeActions(JsonSerializerOptions options) =>
        JsonSerializer.Serialize(
            Actions.Select((action, i) => KeyValuePair.Create(i, action)),
            options
        );
}
