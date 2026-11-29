using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Connections.Features;

namespace Loris.Auth;

public class SocketPermissiveAuthorizationHandler : IAuthorizationHandler
{
    public Task HandleAsync(AuthorizationHandlerContext context)
    {
        if (context.Resource is HttpContext httpContext)
        {
            var connectionItems = httpContext.Features.Get<IConnectionItemsFeature>()?.Items;
            if (connectionItems?.TryGetValue("UnixSocketPath", out var _) ?? false)
            {
                var pendingRequirements = context.PendingRequirements.ToList();
                foreach (var requirement in pendingRequirements)
                {
                    switch (requirement)
                    {
                        // when socket is used, omit the authorization requirements for: Authenticated, Role
                        case RolesAuthorizationRequirement:
                        case DenyAnonymousAuthorizationRequirement:
                            context.Succeed(requirement);
                            break;
                        default:
                            break;
                    }
                }
            }
        }
        return Task.CompletedTask;
    }
}
