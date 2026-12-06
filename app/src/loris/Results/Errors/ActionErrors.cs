using System.Net;

namespace Loris.Results.Errors;

public static class ActionErrors
{
    public static Error HttpRequestFailed(HttpStatusCode code) =>
        Error.Upstream("Http.Request", $"Http request failed with code: {code}");
}
