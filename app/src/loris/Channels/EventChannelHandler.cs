using Loris.Automations;
using Loris.Data;
using Loris.Logging;
using Loris.Messages.Event;

namespace Loris.Channels;

public class EventChannelHandler(
    ILogger<EventChannelHandler> logger,
    IAutomationIndex index,
    IStateCache stateCache
) : IEventChannelHandler
{
    private readonly ILogger<EventChannelHandler> _logger = logger;
    private readonly IAutomationIndex _index = index;
    private readonly IStateCache _stateCache = stateCache;

    public async Task HandleAsync(IEventMessage message, CancellationToken stoppingToken)
    {
        _logger.EventReceived(message);

        if (!_index.TryGet(message.Event, out var automations))
            return;

        var filtered = automations.Where(a => MatchesTrigger(a, message)).Where(MatchesConditions);

        foreach (var automation in filtered)
        {
            foreach (var (key, action) in automation.Actions)
            {
                var result = await action(stoppingToken);
                // TODO: handle result
            }
        }
    }

    private bool MatchesTrigger(CompiledAutomation automation, IEventMessage message)
    {
        if (!automation.TriggerFilter(message))
            return false;

        _logger.AutomationTriggered(automation.AutomationId, automation.Name, message);
        return true;
    }

    private bool MatchesConditions(CompiledAutomation automation)
    {
        if (automation.Conditions.All(cond => cond.Value(_stateCache)))
        {
            _logger.AutomationConditionsMet(automation.AutomationId, automation.Name);
            return true;
        }

        _logger.AutomationConditionsNotMet(automation.AutomationId, automation.Name);
        return false;
    }
}
