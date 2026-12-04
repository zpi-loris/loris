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
            foreach (var action in automation.Actions)
            {
                // TODO: catch a result, log the error or confirmation
                // var result = await action(stoppingToken);
                await action(stoppingToken);
            }
        }
    }

    private bool MatchesTrigger(CompiledAutomation automation, IEventMessage message)
    {
        if (!automation.TriggerFilter(message))
            return false;

        _logger.AutomationTriggered(automation.Id, automation.Name, message);
        return true;
    }

    private bool MatchesConditions(CompiledAutomation automation)
    {
        if (automation.Conditions.All(cond => cond(_stateCache)))
        {
            _logger.AutomationConditionsMet(automation.Id, automation.Name);
            return true;
        }

        _logger.AutomationConditionsNotMet(automation.Id, automation.Name);
        return false;
    }
}
