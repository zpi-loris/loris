namespace Loris.Results.Errors;

public static class ActionErrors
{
    public static Error HttpRequestFailed(string response) =>
        Error.Upstream("Http.Request", $"Http request failed with response: {response}");
}
