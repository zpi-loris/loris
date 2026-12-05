using Loris.Auth;
using Loris.Automations;
using Loris.Contracts.Automation;
using Loris.Controllers.Extensions;
using Loris.OpenApi;
using Loris.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Loris.Controllers;

[Route("api/[controller]")]
[ApiController]
[ProducesUnauthenticated]
public class AutomationsController(IAutomationService service) : ControllerBase
{
    private readonly IAutomationService _service = service;

    /// <summary>
    /// Get automation logs
    /// </summary>
    /// <remarks>
    /// Returns a list of automation logs for the specified date range.
    /// If no date range is specified, the default is the last 24 hours.
    /// </remarks>
    [HttpGet("logs")]
    [ProducesSuccess]
    public async Task<IEnumerable<AutomationLogResponse>> GetLogs(
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        CancellationToken ct
    )
    {
        if (!from.HasValue)
        {
            from = DateTime.UtcNow - TimeSpan.FromDays(1);
        }
        if (!to.HasValue)
        {
            to = DateTime.UtcNow;
        }
        return await _service.GetLogsAsync(from.Value, to.Value, ct);
    }

    /// <summary>
    /// Validate rules
    /// </summary>
    /// <remarks>
    /// Validates a list of automation rules, returning any validation errors found.
    /// This does not apply the rules yet
    /// </remarks>
    [HttpPost("validate")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesSuccessNoContent]
    [ProducesAutomationValidationError]
    [ProducesUnauthorized]
    [ProducesBadRequest]
    public async Task<IActionResult> Validate(
        [FromBody] IReadOnlyList<AutomationDto> rules,
        CancellationToken ct
    )
    {
        var duplicateIds = rules.GroupBy(r => r.Id).Where(g => g.Count() > 1);
        if (duplicateIds.Any())
        {
            return this.DuplicateProblem(duplicateIds.SelectMany(s => s));
        }

        var errors = await _service.ValidateAsync(rules, ct);
        if (errors.Count > 0)
        {
            return this.ErrorProblem(errors);
        }

        return NoContent();
    }

    /// <summary>
    /// Apply rules
    /// </summary>
    /// <remarks>
    /// Applies a list of automation rules, returning any validation errors found.
    /// This will apply the rules to the system if they are valid
    /// </remarks>
    [HttpPost("apply")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesSuccessNoContent]
    [ProducesAutomationValidationError]
    [ProducesUnauthorized]
    [ProducesBadRequest]
    public async Task<IActionResult> Apply(
        [FromBody] IReadOnlyList<AutomationDto> rules,
        CancellationToken ct
    )
    {
        var duplicateIds = rules.GroupBy(r => r.Id).Where(g => g.Count() > 1);
        if (duplicateIds.Any())
        {
            return this.DuplicateProblem(duplicateIds.SelectMany(s => s));
        }

        var errors = await _service.ApplyAsync(rules, cancellationToken: ct);
        if (errors.Count > 0)
        {
            return this.ErrorProblem(errors);
        }

        return NoContent();
    }

    /// <summary>
    /// Get current rules
    /// </summary>
    /// <remarks>
    /// Returns the current automation rules applied to the system
    /// </remarks>
    [HttpGet]
    [ProducesSuccess]
    public async Task<IEnumerable<AutomationDto>> GetCurrent(CancellationToken ct) =>
        await _service.GetAppliedAsync(ct);
}
