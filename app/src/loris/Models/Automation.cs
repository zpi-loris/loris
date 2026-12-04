using System.Text.Json;
using Loris.Automations;
using Loris.Automations.Actions;
using Loris.Automations.Conditions;
using Loris.Automations.Triggers;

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
}
