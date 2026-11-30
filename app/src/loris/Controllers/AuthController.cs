using Loris.Auth;
using Loris.Contracts.Auth;
using Loris.Controllers.Extensions;
using Loris.OpenApi;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Loris.Controllers;

[ApiController]
[Route("auth/")]
[Produces("application/json")]
public class AuthController(IAuthService authService) : ControllerBase
{
    private readonly IAuthService _authService = authService;

    /// <summary>
    /// Login user
    /// </summary>
    /// <remarks>
    /// Authenticates a user and returns a JWT token if the credentials are valid.
    /// </remarks>
    [HttpPost]
    [AllowAnonymous]
    [ProducesSuccess]
    [ProducesBadRequest]
    [ProducesInvalidCredentials]
    public async Task<ActionResult<LoginResponse>> Login(
        [FromBody] LoginRequest request,
        CancellationToken ct
    ) => this.ToActionResult(await _authService.Login(request, ct));
}
