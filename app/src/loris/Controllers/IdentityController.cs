using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Loris.Contracts.User;
using Loris.Extensions;
using Loris.Models;
using Loris.OpenApi;
using Loris.Services;
using Microsoft.AspNetCore.Mvc;

namespace Loris.Controllers;

[ApiController]
[Route("api/me")]
[Produces("application/json")]
[ProducesUnauthenticated]
[ProducesSuccess]
public class IdentityController(IUserService userService) : ControllerBase
{
    private readonly IUserService _userService = userService;

    /// <summary>
    /// Get current user
    /// </summary>
    /// <remarks>
    /// Retrieves the details of the currently authenticated user.
    /// </remarks>
    [HttpGet]
    public async Task<ActionResult<UserResponse>> GetMe(CancellationToken ct)
    {
        var claimsIdentity = User.Identity as ClaimsIdentity;
        var subject = claimsIdentity!.FindFirst(JwtRegisteredClaimNames.Sub);
        var userId = Guid.Parse(subject!.Value);
        return this.ToActionResult(await _userService.GetUserAsync(userId, ct));
    }

    /// <summary>
    /// Update current user
    /// </summary>
    /// <remarks>
    /// Updates the details of the currently authenticated user.
    /// </remarks>
    [HttpPatch]
    [ProducesBadRequest]
    [ProducesUserConflict]
    public async Task<ActionResult<UserResponse>> Update(
        [FromBody] UpdateMeRequest request,
        CancellationToken ct
    )
    {
        var claimsIdentity = User.Identity as ClaimsIdentity;
        var subject = claimsIdentity!.FindFirst(JwtRegisteredClaimNames.Sub);
        var userId = Guid.Parse(subject!.Value);
        var (validationErrors, result) = await _userService.UpdateUserAsync(
            userId,
            new UpdateUserRequest { Username = request.Username, Password = request.Password },
            ct
        );
        if (validationErrors.Count > 0)
        {
            return this.ValidationProblem(validationErrors);
        }
        else
        {
            return this.ToActionResult(result);
        }
    }
}
