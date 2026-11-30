using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Loris.Auth;
using Loris.Background;
using Loris.Channels;
using Loris.Data;
using loris.Extensions;
using Loris.Extensions;
using Loris.Jobs;
using Loris.Json;
using Loris.Models;
using Loris.MQTT.Client;
using loris.Services;
using Loris.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

// I was unaware that this implicitly sets up UseRouting and UseEndpoints
// middleware consequently at the beginning and the end of the middleware pipeline
var builder = WebApplication.CreateBuilder(args);

var socketPath = Path.Combine("/", "run", "loris", "loris.socket");
if (builder.Environment.IsDevelopment())
{
    socketPath = Path.Combine(Path.GetTempPath(), "loris.socket");
}

builder.WebHost.ConfigureLorisLocalhost(port: 5158);
builder.WebHost.ConfigureLorisUnixSocket(socketPath: socketPath);

// add factory dbContext. It will serve as an entry point for factory retrieval
// as well as single, scoped DbContext instance for each request.
string? connectionString = builder.Configuration.GetConnectionString("Timescale");
builder.Services.AddDbContextFactory<LorisDbContext>(options =>
    options.UseNpgsql(connectionString)
);

//
// Global state
//
builder.Services.AddSingleton<IAutomationIndex, AutomationIndex>();
builder.Services.AddSingleton<IStateCache, StateCache>();

//
// Configure channels for the ingestion subsystem
//
builder.Services.AddChannels();

//
// Pre startup tasks.
// ORDER IS IMPORTANT
//
builder.Services.AddHostedService<PreStartupIdentitySeederJob>();
builder.Services.AddHostedService<PreStartupAutomationJob>();
builder.Services.AddHostedService<PreStartupStateCacheJob>();

// Register background workers
builder.Services.AddHostedService<DeviceChannelConsumer>();
builder.Services.AddHostedService<DbWriteChannelConsumer>();
builder.Services.AddHostedService<EventChannelConsumer>();
builder.Services.AddHostedService<TimeEventProducer>();

// Configure handlers for each channel consumer
builder.Services.AddSingleton<IDeviceChannelHandler, DeviceChannelHandler>();
builder.Services.AddSingleton<IDbWriteChannelHandler, DbWriteChannelHandler>();
builder.Services.AddSingleton<IEventChannelHandler, EventChannelHandler>();

// Register all custom automations blocks compilers
builder.Services.AddAutomationsCompilers();

// Services for controller
builder.Services.AddTransient<IChirpstackService, ChirpstackService>();
builder.Services.AddTransient<IAutomationService, AutomationService>();
builder.Services.AddTransient<IDeviceService, DeviceService>();
builder.Services.AddTransient<IUserService, UserService>();

// Chirpstacks integration background service and device grpc downlink service
builder.Services.AddChirpstackIntegration<ChirpstackIntegrationHandler>(builder.Configuration);
builder.Services.AddChirpstackDeviceService(builder.Configuration);

builder
    .Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(
            new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)
        );
        options.JsonSerializerOptions.TypeInfoResolver = new DefaultJsonTypeInfoResolver
        {
            Modifiers = { OneOfTypesPropertyModifier.Modifier },
        };
    });

builder.Services.AddProblemDetails();

builder.Services.AddLorisOpenApi();

builder.Services.Configure<RouteOptions>(options =>
{
    options.LowercaseUrls = true;
});

builder
    .Services.AddIdentity<User, UserRole>(options =>
    {
        // identity user
        options.User.RequireUniqueEmail = false;

        // paswords
        options.Password.RequiredLength = 8;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireDigit = true;
        options.Password.RequireNonAlphanumeric = false;

        // sign-in
        options.SignIn.RequireConfirmedAccount = false;
        options.SignIn.RequireConfirmedEmail = false;
        options.SignIn.RequireConfirmedPhoneNumber = false;
    })
    .AddEntityFrameworkStores<LorisDbContext>();

builder
    .Services.AddAuthorizationBuilder()
    .AddPolicy(
        "AdminOnly",
        policy => policy.RequireAuthenticatedUser().RequireRole(Role.Admin.ToString())
    )
    .AddFallbackPolicy(
        "AllUsers",
        policy =>
            policy
                .RequireAuthenticatedUser()
                .RequireRole(Role.Admin.ToString(), Role.Viewer.ToString())
    );

builder.Services.AddSingleton<IAuthorizationHandler, SocketPermissiveAuthorizationHandler>();

var app = builder.Build();

// development open api and docs serving
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "v1");
    });
}

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.Run();
