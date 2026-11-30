using System.Text.Json;
using loris.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Options;

namespace loris.IntegrationTests.Extensions;

public static class WebApplicationFactoryExtensions
{
    extension(WebApplicationFactory<Program> factory)
    {
        public WebApplicationFactory<Program> WithChirpstackService<TFake>()
            where TFake : class, IChirpstackService =>
            factory.WithWebHostBuilder(builder =>
                builder.ConfigureServices(services =>
                    services.AddTransient<IChirpstackService, TFake>()
                )
            );

        public JsonSerializerOptions GetJsonOptions() =>
            factory
                .Services.GetRequiredService<IOptions<JsonOptions>>()
                .Value.JsonSerializerOptions;
    }
}
