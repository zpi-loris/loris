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
    /// <param name="startup">
    /// A boolean flag indicating whether the method is being called during the startup of the system.<br/>
    /// If set to true, the method may alter the behavior, like skipping the save and replacing of the rules in the database,<br/>
    /// and only applying them to the system.
    /// </param>
    public Task<IReadOnlyList<AutomationError>> ApplyAsync(
        IReadOnlyList<AutomationDto> rules,
        bool startup = false,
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
