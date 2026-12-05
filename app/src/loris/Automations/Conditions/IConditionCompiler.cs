using Loris.Data;

namespace Loris.Automations.Conditions;

public delegate bool ConditionDelegate(IStateCache stateCache);

public interface IConditionCompiler : IAutomationBlockCompiler<IConditionDto, ConditionDelegate> { }
