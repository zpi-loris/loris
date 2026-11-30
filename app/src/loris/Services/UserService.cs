using Loris.Contracts.User;
using Loris.Data;
using Loris.Models;
using Loris.Results;
using Loris.Results.Errors;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Loris.Services;

public class UserService(
    ILogger<UserService> logger,
    UserManager<User> userManager,
    LorisDbContext ctx
) : IUserService
{
    private readonly ILogger<UserService> _logger = logger;
    private readonly UserManager<User> _userManager = userManager;
    private readonly LorisDbContext _ctx = ctx;

    public async Task<(
        IReadOnlyList<Error> validationErrors,
        Result<UserResponse> result
    )> CreateUserAsync(CreateUserRequest requestDto, CancellationToken ct = default)
    {
        var errors = new List<Error>();

        var user = new User { UserName = requestDto.Username, ApplicationRole = requestDto.Role };

        using var transaction = await _ctx.Database.BeginTransactionAsync(ct);

        var createResult = await _userManager.CreateAsync(user, requestDto.Password);
        if (!createResult.Succeeded)
        {
            errors.AddRange(
                createResult.Errors.Select(e => Error.Validation(e.Code, e.Description))
            );
        }

        if (!createResult.Succeeded)
        {
            return (errors, Error.None);
        }

        var roleResult = await _userManager.AddToRoleAsync(user, requestDto.Role.ToString());
        if (!roleResult.Succeeded)
        {
            errors.AddRange(roleResult.Errors.Select(e => Error.Validation(e.Code, e.Description)));
        }

        if (errors.Count > 0)
        {
            return (errors, Error.None);
        }

        await transaction.CommitAsync(ct);
        return (errors, UserResponse.FromModel(user));
    }

    public async Task<Result> DeleteUserAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return UserErrors.NotFound(userId.ToString());
        }
        await _userManager.RemoveFromRoleAsync(user, user.ApplicationRole.ToString());
        await _userManager.DeleteAsync(user);
        return Result.Success();
    }

    public async Task<Result<UserResponse>> GetUserAsync(
        Guid userId,
        CancellationToken ct = default
    )
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return UserErrors.NotFound(userId.ToString());
        }
        return UserResponse.FromModel(user);
    }

    public async Task<Result<IEnumerable<UserResponse>>> ListUsersAsync(
        List<Role> rolesFilterList,
        CancellationToken ct = default
    )
    {
        var query = _userManager.Users.AsNoTracking();

        if (rolesFilterList.Count > 0)
        {
            query = query.Where(user => rolesFilterList.Contains(user.ApplicationRole));
        }

        return await query.Select(user => UserResponse.FromModel(user)).ToListAsync(ct);
    }

    public async Task<(
        IReadOnlyList<Error> validationErrors,
        Result<UserResponse> result
    )> UpdateUserAsync(Guid userId, UpdateUserRequest requestDto, CancellationToken ct = default)
    {
        var errors = new List<Error>();

        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return (errors, UserErrors.NotFound(userId.ToString()));
        }

        var shouldUpdate = false;
        using var transaction = await _ctx.Database.BeginTransactionAsync(ct);

        if (requestDto.Username is not null)
        {
            user.UserName = requestDto.Username;
            shouldUpdate = true;
        }

        if (requestDto.Password is not null)
        {
            await _userManager.RemovePasswordAsync(user);
            var result = await _userManager.AddPasswordAsync(user, requestDto.Password);
            if (!result.Succeeded)
            {
                errors.AddRange(result.Errors.Select(e => Error.Validation(e.Code, e.Description)));
            }
        }

        if (requestDto.Role is Role role)
        {
            var currentRoles = await _userManager.GetRolesAsync(user);
            var roleString = requestDto.Role.ToString()!;
            if (!await _userManager.IsInRoleAsync(user, roleString))
            {
                await _userManager.RemoveFromRolesAsync(user, currentRoles);
            }
            await _userManager.AddToRoleAsync(user, roleString);

            user.ApplicationRole = role;
            shouldUpdate = true;
        }

        if (shouldUpdate)
        {
            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                errors.AddRange(result.Errors.Select(e => Error.Validation(e.Code, e.Description)));
            }
        }

        if (errors.Count > 0)
        {
            return (errors, Error.None);
        }

        await transaction.CommitAsync(ct);
        return (errors, UserResponse.FromModel(user));
    }
}
