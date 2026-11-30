using Loris.Auth;
using Loris.Automations;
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
