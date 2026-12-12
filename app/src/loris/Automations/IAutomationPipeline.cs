namespace Loris.Automations;

public interface IAutomationPipeline
{
    Task<IReadOnlyList<AutomationError>> ValidateAsync(
        IReadOnlyList<AutomationDto> rules,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Validates, compiles, and loads rules into the runtime index.
    /// </summary>
    /// <param name="ignoreInvalidRules">
    /// When true, valid rules are still compiled and indexed while errors are returned.
    /// When false, any validation error aborts indexing and returns the errors.
    /// </param>
    Task<IReadOnlyList<AutomationError>> ApplyAsync(
        IReadOnlyList<AutomationDto> rules,
        bool ignoreInvalidRules = false,
        CancellationToken cancellationToken = default
    );
}
