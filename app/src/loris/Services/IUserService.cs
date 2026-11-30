using Loris.Contracts.User;
using Loris.Models;
using Loris.Results;

namespace Loris.Services;

public interface IUserService
{
    public Task<Result<IEnumerable<UserResponse>>> ListUsersAsync(
        List<Role> rolesFilterList,
        CancellationToken ct = default
    );
    public Task<Result<UserResponse>> GetUserAsync(Guid userId, CancellationToken ct = default);
    public Task<(
        IReadOnlyList<Error> validationErrors,
        Result<UserResponse> result
    )> CreateUserAsync(CreateUserRequest requestDto, CancellationToken ct = default);
    public Task<(
        IReadOnlyList<Error> validationErrors,
        Result<UserResponse> result
    )> UpdateUserAsync(Guid userId, UpdateUserRequest requestDto, CancellationToken ct = default);
    public Task<Result> DeleteUserAsync(Guid userId, CancellationToken ct = default);
}
