using Loris.Automations;
using Loris.Contracts.Automation;
using Loris.Models;
using Loris.Results;

namespace Loris.Services;

public interface IAutomationService
{
    public Task<IReadOnlyList<AutomationError>> ValidateAsync(
        IReadOnlyList<AutomationDto> rules,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Applies the specified automation rules to the system.
    /// </summary>
    /// <param name="rules">
    /// The list of automation rules (DTO) to be applied.
    /// </param>
    public Task<IReadOnlyList<AutomationError>> ApplyAsync(
        IReadOnlyList<AutomationDto> rules,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Returns currently applied automations that are saved in the database.
    /// </summary>
    public Task<IEnumerable<AutomationDto>> GetAppliedAsync(
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Returns automation logs for each action invoked
    /// </summary>
    public Task<IEnumerable<AutomationLogResponse>> GetLogsAsync(
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default
    );
}
