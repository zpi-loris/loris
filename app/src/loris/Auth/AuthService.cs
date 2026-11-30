using Loris.Contracts.Auth;
using Loris.Models;
using Loris.Results;
using Loris.Results.Errors;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Loris.Auth;

public class AuthService(UserManager<User> userManager, ITokenService tokenService) : IAuthService
{
    private readonly UserManager<User> _userManager = userManager;
    private readonly ITokenService _tokenService = tokenService;

    public async Task<Result<LoginResponse>> Login(
        LoginRequest request,
        CancellationToken ct = default
    )
    {
        var user = await _userManager.Users.FirstOrDefaultAsync(
            user => user.UserName == request.Username,
            ct
        );

        if (user is null || !await _userManager.CheckPasswordAsync(user, request.Password))
        {
            return AuthErrors.AuthorizationFailed();
        }

        var (token, expiresAt) = _tokenService.CreateToken(user);

        return new LoginResponse() { Token = token, ExpiresAt = expiresAt };
    }
}
