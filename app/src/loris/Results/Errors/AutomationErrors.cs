using System.Net;

namespace Loris.Results.Errors;

public static class AutomationErrors
{
    public static Error NotFound(Guid id) =>
        Error.NotFound("Automations.NotFound", $"No automation was found with id {id}.");

    public static Error HttpRequestFailed(HttpStatusCode code) =>
        Error.Upstream("Action.Http", $"Http request failed with code: {code}");

    public static Error ActionFailed() =>
        Error.Failure("Action.Any", $"Action failed with unknown reason");
}
