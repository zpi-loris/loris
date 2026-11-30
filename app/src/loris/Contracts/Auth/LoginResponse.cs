namespace Loris.Contracts.Auth;

public record LoginResponse
{
    public required string Token { get; set; }
    public required DateTime ExpiresAt { get; set; }
}
