namespace Loris.Results.Errors;

public static class AuthErrors
{
    public static Error AuthorizationFailed() =>
        Error.Authentication("Auth.Unathorized", $"Authorization failed for given credentials");
}
