using System.Text.Json;
using Loris.Automations;
using Loris.Automations.Actions;
using Loris.Automations.Conditions;
using Loris.Automations.Triggers;
using Loris.Json.Extensions;

namespace Loris.Models;

public class Automation
{
    public Guid AutomationId { get; set; }

    public string Name { get; set; } = null!;

    public string Triggers { get; set; } = null!;

    public string Conditions { get; set; } = null!;

    public string Actions { get; set; } = null!;

    //
    // REFERENCES
    //

    public ICollection<Function> Functions { get; } = [];

    public ICollection<Sensor> Sensors { get; } = [];

    public static Automation FromDto(AutomationDto dto, JsonSerializerOptions options) =>
        new()
        {
            AutomationId = dto.Id,
            Name = dto.Name,
            Triggers = dto.KeySerializeTriggers(options),
            Conditions = dto.KeySerializeConditions(options),
            Actions = dto.KeySerializeActions(options),
        };

    public KeyValuePair<int, ITriggerDto>[] DeserializeTriggers(JsonSerializerOptions options) =>
        Triggers.FromDbJson<KeyValuePair<int, ITriggerDto>[]>(options);

    public KeyValuePair<int, IConditionDto>[] DeserializeConditions(
        JsonSerializerOptions options
    ) => Conditions.FromDbJson<KeyValuePair<int, IConditionDto>[]>(options);

    public KeyValuePair<int, IActionDto>[] DeserializeActions(JsonSerializerOptions options) =>
        Actions.FromDbJson<KeyValuePair<int, IActionDto>[]>(options);
}
