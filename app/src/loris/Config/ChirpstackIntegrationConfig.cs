using Loris.MQTT.Client;

namespace Loris.Config;

public static class ChirpstackIntegrationConfig
{
    extension(WebApplicationBuilder builder)
    {
        public WebApplicationBuilder AddConfigChirpstackIntegration<THandler>()
            where THandler : class, IChirpstackIntegrationHandler
        {
            var conf = builder.Configuration.GetSection("Chirpstack").GetSection("Integration");

            var host = conf["Host"];

            if (host == null)
            {
                throw new ArgumentNullException(
                    paramName: host,
                    message: "Chirpstack integration host environment variable is not set"
                );
            }

            if (!int.TryParse(conf["Port"], out int port))
            {
                port = 1883;
            }

            if (!int.TryParse(conf["ReconnectInterval"], out var reconnectInterval))
            {
                reconnectInterval = 5;
            }

            if (!int.TryParse(conf["ConnectTimeout"], out var connectTimeout))
            {
                connectTimeout = 5;
            }

            // All important settings
            var settings = new ChirpstackIntegrationSettings
            {
                Host = host,
                Port = port,
                ReconnectInterval = reconnectInterval,
                ConnectTimeout = connectTimeout,
            };

            // filtering by application id
            if (Guid.TryParse(conf["ApplicationId"], out var applicationId))
            {
                settings = settings with { ApplicationId = applicationId };
            }

            builder.Services.AddSingleton(settings);

            builder.Services.AddSingleton<IChirpstackIntegrationHandler, THandler>();

            builder.Services.AddHostedService<ChirpstackIntegration>();

            return builder;
        }
    }
}
