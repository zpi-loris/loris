using Loris.Models;

namespace Loris.Contracts.User;

public record UserResponse
{
    public Guid Id { get; init; }
    public string Username { get; init; } = null!;
    public Role Role { get; set; }

    public static UserResponse FromModel(Models.User user)
    {
        return new UserResponse
        {
            Id = user.Id,
            Username = user.UserName!,
            Role = user.ApplicationRole,
        };
    }
}
