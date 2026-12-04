using Loris.Results;

namespace Loris.Automations.Actions;

public delegate Task<Result> ActionDelegate(CancellationToken cancellationToken);

public interface IActionCompiler : IAutomationBlockCompiler<IActionDto, ActionDelegate> { }
