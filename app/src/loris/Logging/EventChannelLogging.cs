using Loris.Messages.Event;
using Loris.Results;

namespace Loris.Logging;

public static partial class EventChannelLogging
{
    [LoggerMessage(
        EventId = 4000,
        Level = LogLevel.Information,
        Message = "New event received: {EventMessage}"
    )]
    public static partial void EventReceived(this ILogger logger, IEventMessage Eventmessage);

    [LoggerMessage(
        EventId = 4001,
        Level = LogLevel.Information,
        Message = "Automation {Id} {Name} triggered by event: {EventMessage}"
    )]
    public static partial void AutomationTriggered(
        this ILogger logger,
        Guid id,
        string name,
        IEventMessage Eventmessage
    );

    [LoggerMessage(
        EventId = 4002,
        Level = LogLevel.Information,
        Message = "Automation {Id} {Name} conditions met"
    )]
    public static partial void AutomationConditionsMet(this ILogger logger, Guid id, string name);

    [LoggerMessage(
        EventId = 4003,
        Level = LogLevel.Information,
        Message = "Automation {Id} {Name} conditions not met"
    )]
    public static partial void AutomationConditionsNotMet(
        this ILogger logger,
        Guid id,
        string name
    );

    [LoggerMessage(
        EventId = 4004,
        Level = LogLevel.Information,
        Message = "Automation {Id} {Name} action {ActionKey} succeeded"
    )]
    public static partial void AutomationActionSucceeded(
        this ILogger logger,
        Guid id,
        string name,
        int actionKey
    );

    [LoggerMessage(
        EventId = 4005,
        Level = LogLevel.Warning,
        Message = "Automation {Id} {Name} action {ActionKey} failed with result: {Result}"
    )]
    public static partial void AutomationActionFailed(
        this ILogger logger,
        Guid id,
        string name,
        int actionKey,
        Result result
    );
}
