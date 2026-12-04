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
            JsonSerializer
                .Deserialize<KeyValuePair<int, ITriggerDto>[]>(model.Triggers, jsonOptions)!
                .OrderBy(kv => kv.Key)
                .Select(kv => kv.Value)
                .ToList(),
            JsonSerializer
                .Deserialize<KeyValuePair<int, IConditionDto>[]>(model.Conditions, jsonOptions)!
                .OrderBy(kv => kv.Key)
                .Select(kv => kv.Value)
                .ToList(),
            JsonSerializer
                .Deserialize<KeyValuePair<int, IActionDto>[]>(model.Actions, jsonOptions)!
                .OrderBy(kv => kv.Key)
                .Select(kv => kv.Value)
                .ToList()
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
