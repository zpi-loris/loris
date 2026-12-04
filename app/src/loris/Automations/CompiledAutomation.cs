using Loris.Automations.Actions;
using Loris.Data;
using Loris.Events;
using Loris.Messages.Event;
using Loris.Results;

namespace Loris.Automations;

public record CompiledAutomation(
    Guid Id,
    string Name,
    IEvent Trigger,
    Func<IEventMessage, bool> TriggerFilter,
    IReadOnlyList<Func<IStateCache, bool>> Conditions,
    IReadOnlyList<Func<CancellationToken, Task<Result<IActionDto>>>> Actions
) { }
