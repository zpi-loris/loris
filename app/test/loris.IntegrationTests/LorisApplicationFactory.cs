using System.Data.Common;
using Loris.Auth;
using Loris.Data;
using loris.IntegrationTests.Fakes;
using Loris.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Respawn;
using Testcontainers.PostgreSql;

namespace loris.IntegrationTests;

public sealed class LorisApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string CollectionKey = "HostWithTimescale";

    public List<FakeUser> Users { get; set; } = [];

    private readonly PostgreSqlContainer _timescaleContainer = new PostgreSqlBuilder(
        "timescale/timescaledb:latest-pg18"
    ).Build();

    private DbConnection _dbConnection = null!;
    private Respawner _respawner = null!;

    public async ValueTask InitializeAsync()
    {
        await _timescaleContainer.StartAsync();

        // apply migrations
        using var scope = Services.CreateScope();
        var ctx = scope.ServiceProvider.GetRequiredService<LorisDbContext>();
        await ctx.Database.MigrateAsync();

        // setup respawner
        _dbConnection = new NpgsqlConnection(_timescaleContainer.GetConnectionString());
        await _dbConnection.OpenAsync();
        await InitializeRespawnerAsync();

        // seed first users
        await SeedUsersAsync();
    }

    public override async ValueTask DisposeAsync()
    {
        await _timescaleContainer.DisposeAsync();
        await base.DisposeAsync();
    }

    public async Task ResetDatabaseAsync()
    {
        await _respawner.ResetAsync(_dbConnection);
        await SeedUsersAsync();
    }

    public string GetTokenFor(Role role)
    {
        var fakeUser =
            Users.FirstOrDefault(u => u.ApplicationRole == role)
            ?? throw new InvalidOperationException(
                $"There is no fake {role} in the web app factory list"
            );

        var (token, _) = Services
            .GetRequiredService<ITokenService>()
            .CreateToken(fakeUser.GetPartialUser());

        return token;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(Environments.Development);
        Environment.SetEnvironmentVariable(
            "ConnectionStrings:Timescale",
            _timescaleContainer.GetConnectionString()
        );
        MockChirpstackConfiguration();
        builder.ConfigureServices(services =>
        {
            // remove prestartup jobs, since we don't have migrations and rest initialized
            var hostedServiceDescriptors = services
                .Where(descriptor => descriptor.ServiceType == typeof(IHostedService))
                .ToList();

            foreach (var descriptor in hostedServiceDescriptors)
            {
                services.Remove(descriptor);
            }

            // replace state cache with fake implementation with Clear() method
            var stateCacheDescriptor = services.FirstOrDefault(descriptor =>
                descriptor.ServiceType == typeof(IStateCache)
            );
            services.Remove(stateCacheDescriptor!);
            services.AddSingleton<IStateCache, FakeStateCache>();
        });
    }

    private void MockChirpstackConfiguration()
    {
        Environment.SetEnvironmentVariable("Chirpstack:Integration:Host", "0.0.0.0");
        Environment.SetEnvironmentVariable("Chirpstack:DeviceService:Host", "0.0.0.0");
        Environment.SetEnvironmentVariable(
            "JwtSettings:Key",
            "this-is-a-demo-key-please-replace-with-a-long-random-secret-256-bit"
        );
        Environment.SetEnvironmentVariable("JwtSettings:Issuer", "https://loris.com");
        Environment.SetEnvironmentVariable("JwtSettings:Audience", "https://loris-api.com");
        Environment.SetEnvironmentVariable("JwtSettings:ExpiryMinutes", "15");
    }

    private async Task InitializeRespawnerAsync()
    {
        _respawner = await Respawner.CreateAsync(
            _dbConnection,
            new RespawnerOptions { SchemasToInclude = ["public"], DbAdapter = DbAdapter.Postgres }
        );
    }

    private async Task SeedUsersAsync()
    {
        using var scope = Services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<UserRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();

        foreach (var item in Enum.GetValues<Role>())
        {
            var role = item.ToString();
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new UserRole(role));
            }
        }

        Users =
        [
            new("someAdmin", "Admin123", Role.Admin),
            new("someViewer", "Viewer123", Role.Viewer),
        ];

        foreach (var fake in Users)
        {
            var user = new User
            {
                Id = fake.Id,
                UserName = fake.Username,
                ApplicationRole = fake.ApplicationRole,
            };

            await userManager.CreateAsync(user, fake.Password);
            await userManager.AddToRoleAsync(user, fake.ApplicationRole.ToString());
        }
    }
}

[CollectionDefinition(LorisApplicationFactory.CollectionKey)]
public class DatabaseCollection : ICollectionFixture<LorisApplicationFactory> { }
