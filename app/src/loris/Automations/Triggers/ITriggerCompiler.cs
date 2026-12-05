using Loris.Events;
using Loris.Messages.Event;

namespace Loris.Automations.Triggers;

public delegate bool TriggerFilterDelegate(IEventMessage message);

public interface ITriggerCompiler
    : IAutomationBlockCompiler<ITriggerDto, (IEvent, TriggerFilterDelegate)> { }
