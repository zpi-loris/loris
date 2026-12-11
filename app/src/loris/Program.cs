using Loris.Auth;
using Loris.Automations;
using Loris.Background;
using Loris.Channels;
using Loris.Config;
using Loris.Data;
using Loris.Downlinks;
using Loris.Jobs;
using Loris.MQTT.Client;
using Loris.Services;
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
builder.AddConfigIngestionChannels();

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
builder.Services.AddHostedService<ConfirmedDownlinkWorker>();

// Configure handlers for each ingestion channels consumers
builder.Services.AddSingleton<IDeviceChannelHandler, DeviceChannelHandler>();
builder.Services.AddSingleton<IDbWriteChannelHandler, DbWriteChannelHandler>();
builder.Services.AddSingleton<IEventChannelHandler, EventChannelHandler>();
builder.Services.AddSingleton<IAckChannelHandler, AckChannelHandler>();

// Automation Engine
builder.Services.AddConfigAutomationsCompilers();
builder.Services.AddTransient<IAutomationPipeline, AutomationPipeline>();

// add httpClientFactory for automations
builder.Services.AddHttpClient();

// Services
builder.Services.AddTransient<IChirpstackService, ChirpstackService>();
builder.Services.AddTransient<IAutomationService, AutomationService>();
builder.Services.AddTransient<IDeviceService, DeviceService>();
builder.Services.AddTransient<IFunctionService, FunctionService>();
builder.Services.AddTransient<ISensorService, SensorService>();
builder.Services.AddTransient<IUserService, UserService>();
builder.Services.AddTransient<IAuthService, AuthService>();
builder.Services.AddTransient<ITokenService, TokenService>();

// Chirpstacks integration background service and device grpc downlink service
builder.AddConfigChirpstackIntegration<ChirpstackIntegrationHandler>();
builder.AddConfigChirpstackDeviceService();

builder.Services.AddConfigControllers();
builder.Services.AddConfigIdentity();
builder.AddConfigAuth();

builder.Services.AddProblemDetails();

builder.Services.AddConfigLorisOpenApi();

builder.Services.Configure<RouteOptions>(options =>
{
    options.LowercaseUrls = true;
});

builder.AddConfigCors();

var app = builder.Build();

// dev only options including open api and non restrictive cors
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    app.MapScalarApiReference().AllowAnonymous();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "v1");
    });

    app.UseCors(CorsConfig.DevPolicy);
}

app.UseCors(CorsConfig.EnvHostPolicy);

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.Run();
