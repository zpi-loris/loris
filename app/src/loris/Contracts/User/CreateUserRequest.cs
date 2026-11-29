using Loris.Models;

namespace Loris.Contracts.User;

public record CreateUserRequest
{
    public required string Username { get; set; }
    public required string Password { get; set; }
    public required Role Role { get; set; }
}
