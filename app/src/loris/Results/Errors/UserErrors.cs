using Loris.Models;

namespace Loris.Results.Errors;

public static class UserErrors
{
    public static Error NotFound(string userId) =>
        Error.NotFound("Users.NotFound", $"User with ID '{userId}' was not found.");
}
