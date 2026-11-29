using Loris.Models;

namespace Loris.Contracts.User;

public record UpdateUserRequest
{
    public string? Username { get; set; }
    public string? Password { get; set; }
    public Role? Role { get; set; }
}
