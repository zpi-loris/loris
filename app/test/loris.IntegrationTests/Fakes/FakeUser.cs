using Loris.Models;

namespace Loris.IntegrationTests.Fakes;

public record FakeUser(string Username, string Password, Role ApplicationRole)
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public User GetPartialUser() =>
        new()
        {
            Id = Id,
            UserName = Username,
            ApplicationRole = ApplicationRole,
        };
}
