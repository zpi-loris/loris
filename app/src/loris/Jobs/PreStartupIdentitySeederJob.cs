using Loris.Logging;
using Loris.Models;
using Microsoft.AspNetCore.Identity;

namespace Loris.Jobs;

public class PreStartupIdentitySeederJob(
    ILogger<PreStartupIdentitySeederJob> logger,
    IServiceScopeFactory serviceScopeFactory
) : IHostedService
{
    private readonly ILogger<PreStartupIdentitySeederJob> _logger = logger;
    private readonly IServiceScopeFactory _scopeFactory = serviceScopeFactory;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<UserRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();

        foreach (var item in Enum.GetValues<Role>())
        {
            cancellationToken.ThrowIfCancellationRequested();
            var role = item.ToString();
            if (!await roleManager.RoleExistsAsync(role))
            {
                _logger.SeedingRole(role);
                await roleManager.CreateAsync(new UserRole(role));
            }
        }

        cancellationToken.ThrowIfCancellationRequested();

        if (await userManager.FindByNameAsync("admin") is null)
        {
            _logger.SeedingUser("admin");
            var admin = new User { UserName = "admin", ApplicationRole = Role.Admin };
            await userManager.CreateAsync(admin, "Admin123");
            await userManager.AddToRoleAsync(admin, Role.Admin.ToString());
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
