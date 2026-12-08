using System.Threading.Channels;
using Loris.Automations;
using Loris.Automations.Actions;
using Loris.Data;
using Loris.Logging;
using Loris.Messages.Database;
using Loris.Messages.Event;
using Loris.Results;
using Loris.Results.Errors;

namespace Loris.Channels;

public class EventChannelHandler(
    ILogger<EventChannelHandler> logger,
    ChannelWriter<IDbWriteMessage> dbWriteChannelWriter,
    IAutomationIndex index,
    IStateCache stateCache
) : IEventChannelHandler
{
    private readonly ILogger<EventChannelHandler> _logger = logger;
    private readonly ChannelWriter<IDbWriteMessage> _dbWriteChannel = dbWriteChannelWriter;
    private readonly IAutomationIndex _index = index;
    private readonly IStateCache _stateCache = stateCache;

    public async Task HandleAsync(IEventMessage message, CancellationToken stoppingToken)
    {
        _logger.EventReceived(message);

        if (!_index.TryGet(message.Event, out var compiled))
            return;

        var filtered = compiled.Where(a => MatchesTrigger(a, message));

        foreach (var single in filtered)
        {
            if (!MatchesConditions(single, out var keyMetList))
            {
                _logger.AutomationConditionsNotMet(single.AutomationId, single.Name);
                await SaveAutomationLogs(single, keyMetList, actionsResults: null);

                // abort this automation
                continue;
            }

            _logger.AutomationConditionsMet(single.AutomationId, single.Name);

            var tasks = single.Actions.Select(actionKeyValue =>
                InvokeAction(actionKeyValue, single, stoppingToken)
            );
            var results = (await Task.WhenAll(tasks)).ToDictionary();
            await SaveAutomationLogs(single, keyMetList, results);
        }
    }

    private async Task<KeyValuePair<int, Result>> InvokeAction(
        KeyValuePair<int, ActionDelegate> actionKeyValue,
        CompiledAutomation automation,
        CancellationToken stoppingToken
    )
    {
        var (key, action) = actionKeyValue;
        try
        {
            var result = await action(stoppingToken);
            if (result.IsFailure)
            {
                _logger.AutomationActionFailed(
                    automation.AutomationId,
                    automation.Name,
                    key,
                    result
                );
            }
            else
            {
                _logger.AutomationActionSucceeded(automation.AutomationId, automation.Name, key);
            }
            return KeyValuePair.Create(key, result);
        }
        catch (Exception ex)
        {
            _logger.AutomationActionException(ex, automation.AutomationId, automation.Name, key);
            return KeyValuePair.Create(key, Result.Failure(AutomationErrors.ActionFailed()));
        }
    }

    private bool MatchesTrigger(CompiledAutomation automation, IEventMessage message)
    {
        if (!automation.TriggerFilter(message))
            return false;

        _logger.AutomationTriggered(automation.AutomationId, automation.Name, message);
        return true;
    }

    private bool MatchesConditions(CompiledAutomation automation, out Dictionary<int, bool> keyMet)
    {
        var matches = true;
        var dict = new Dictionary<int, bool>(automation.Conditions.Count);
        foreach (var (key, condition) in automation.Conditions)
        {
            var met = condition(_stateCache);
            matches = matches && met;
            dict.Add(key, met);
        }
        keyMet = dict;
        return matches;
    }

    private async Task SaveAutomationLogs(
        CompiledAutomation compiled,
        Dictionary<int, bool> conditionsMet,
        Dictionary<int, Result>? actionsResults
    )
    {
        await _dbWriteChannel.WriteAsync(
            new AutomationLogWriteMessage
            {
                AutomationId = compiled.AutomationId,
                TriggerKey = compiled.TriggerKey,
                ConditionsMet = conditionsMet,
                ActionsResults = actionsResults,
            }
        );
    }
}
