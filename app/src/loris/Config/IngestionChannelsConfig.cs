using System.Threading.Channels;
using Loris.Messages.Database;
using Loris.Messages.Device;
using Loris.Messages.Event;
//
// resolve ambiguity with Grpc.Channel with alias
using AsyncChannel = System.Threading.Channels.Channel;

namespace Loris.Config;

public static class IngestionChannelsConfig
{
    extension(WebApplicationBuilder builder)
    {
        public WebApplicationBuilder AddConfigIngestionChannels()
        {
            // NOTE: single options instance for tests only
            var boundedOptions = new BoundedChannelOptions(capacity: 5_000)
            {
                FullMode = BoundedChannelFullMode.DropOldest,
                SingleWriter = false,
                SingleReader = true,
            };

            var deviceChannel = AsyncChannel.CreateBounded<IDeviceMessage>(boundedOptions);
            var dbWriteChannel = AsyncChannel.CreateBounded<IDbWriteMessage>(boundedOptions);
            var eventChannel = AsyncChannel.CreateBounded<IEventMessage>(boundedOptions);

            builder.Services.AddSingleton(deviceChannel.Writer);
            builder.Services.AddSingleton(deviceChannel.Reader);

            builder.Services.AddSingleton(dbWriteChannel.Writer);
            builder.Services.AddSingleton(dbWriteChannel.Reader);

            builder.Services.AddSingleton(eventChannel.Writer);
            builder.Services.AddSingleton(eventChannel.Reader);

            var ackChannel = AsyncChannel.CreateBounded<AckMessage>(
                new BoundedChannelOptions(capacity: 1_000)
                {
                    FullMode = BoundedChannelFullMode.Wait,
                    SingleWriter = true,
                    SingleReader = true,
                }
            );
            builder.Services.AddSingleton(ackChannel.Writer);
            builder.Services.AddSingleton(ackChannel.Reader);

            return builder;
        }
    }
}
