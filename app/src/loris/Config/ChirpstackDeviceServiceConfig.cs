using System.Threading.Channels;
using Chirpstack.Api;
using Grpc.Core;
using Loris.Background;
using Loris.Downlinks;
using Loris.Messages.Device;
using Loris.MQTT.Client;
//
// resolve ambiguity with Grpc.Channel with alias
using AsyncChannel = System.Threading.Channels.Channel;

namespace Loris.Config;

public static class ChirpstackDeviceServiceConfig
{
    extension(WebApplicationBuilder builder)
    {
        public WebApplicationBuilder AddConfigChirpstackDeviceService()
        {
            var conf = builder.Configuration.GetSection("Chirpstack").GetSection("DeviceService");

            builder.Services.Configure<DownlinkSettings>(conf.GetSection("Downlink"));

            var host = conf["Host"];
            int port = int.TryParse(conf["Port"], out port) ? port : 8080;
            var token = conf["ApiToken"];

            ArgumentException.ThrowIfNullOrWhiteSpace(host, "Host");
            ArgumentException.ThrowIfNullOrWhiteSpace(host, "ApiToken");

            // register grpc client factory
            builder
                .Services.AddGrpcClient<DeviceService.DeviceServiceClient>(options =>
                {
                    options.Address = new Uri($"http://{host}:{port}");
                })
                .ConfigureChannel(options =>
                {
                    // TODO: ADD TLS SUPPORT
                    options.UnsafeUseInsecureChannelCallCredentials = true;
                    options.Credentials = ChannelCredentials.Insecure;

                    options.MaxRetryAttempts = 3;
                    options.InitialReconnectBackoff = TimeSpan.FromMilliseconds(500);
                })
                .AddCallCredentials(
                    (context, metadata) =>
                    {
                        // apply authorization to all method calls
                        metadata.Add("Authorization", $"Bearer {token}");
                        return Task.CompletedTask;
                    }
                );

            return builder;
        }
    }
}
