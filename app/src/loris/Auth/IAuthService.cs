using Loris.Contracts.Auth;
using Loris.Results;

namespace Loris.Auth;

public interface IAuthService
{
    public Task<Result<LoginResponse>> Login(LoginRequest request, CancellationToken ct = default);
}
