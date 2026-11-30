namespace Loris.Contracts.User;

public record UpdateMeRequest
{
    public string? Username { get; set; }
    public string? Password { get; set; }
}
