using System.Diagnostics.CodeAnalysis;
using System.Threading.Channels;
using Google.Protobuf;
using Loris.Logging;
using Loris.Messages.Device;
using Loris.Models;
using Loris.Protocol;
using ChirpstackAck = Chirpstack.Integration.AckEvent;
//
// It is by design to alias to not confuse our events
// with chirpstack integration events
using ChirpstackUplink = Chirpstack.Integration.UplinkEvent;

namespace Loris.MQTT.Client;

public class ChirpstackIntegrationHandler(
    ILogger<ChirpstackIntegrationHandler> logger,
    ChannelWriter<IDeviceMessage> channelWriter
) : IChirpstackIntegrationHandler
{
    private readonly ILogger<ChirpstackIntegrationHandler> _logger = logger;

    private readonly ChannelWriter<IDeviceMessage> _deviceChannelWriter = channelWriter;

    public IReadOnlyList<Func<string, CancellationToken, Task>> Subscriptions => [Up, Ack];

    public async Task Up(string jsonPayload, CancellationToken stoppingToken)
    {
        if (TryExtractUplinkMessage(jsonPayload, out var message))
        {
            await _deviceChannelWriter.WriteAsync(message, stoppingToken);
        }
    }

    public async Task Ack(string jsonPayload, CancellationToken stoppingToken)
    {
        if (TryExtractAckMessage(jsonPayload, out var message))
        {
            await _deviceChannelWriter.WriteAsync(message, stoppingToken);
        }
    }

    private bool TryExtractUplinkMessage(
        string json,
        [NotNullWhen(true)] out UplinkMessage? message
    )
    {
        message = default;

        // Decode chirpstack uplink message from MQTT
        ChirpstackUplink uplinkEvent;
        try
        {
            uplinkEvent = ChirpstackUplink.Parser.ParseJson(json);
        }
        catch (InvalidJsonException ex)
        {
            _logger.ChirpstackEventJsonParsingFailed(ex, "uplink", json.Length);
            return false;
        }
        catch (InvalidProtocolBufferException ex)
        {
            _logger.ChirpstackProtoSchemaMismatch(ex, "uplink");
            return false;
        }

        // Decode loris protocol uplink from MQTT message payload
        Uplink uplink;
        try
        {
            uplink = Uplink.Parser.ParseFrom(uplinkEvent.Data);
        }
        catch (InvalidProtocolBufferException ex)
        {
            _logger.LorisUplinkProtobufSchemaMismatch(ex);
            return false;
        }

        DevEui devEui;
        try
        {
            devEui = DevEui.Parse(uplinkEvent.DeviceInfo.DevEui);
        }
        catch (FormatException ex)
        {
            _logger.DevEuiParsingFailed(ex, uplinkEvent.DeviceInfo.DevEui);
            return false;
        }

        // Create Device Channel Uplink Message
        message = new UplinkMessage
        {
            Payload = uplink,
            DevEUI = devEui,
            DateTime = uplinkEvent.Time.ToDateTime(),
        };
        return true;
    }

    private bool TryExtractAckMessage(string json, [NotNullWhen(true)] out AckMessage? message)
    {
        message = default;

        ChirpstackAck ack;
        try
        {
            ack = ChirpstackAck.Parser.ParseJson(json);
        }
        catch (InvalidJsonException ex)
        {
            _logger.ChirpstackEventJsonParsingFailed(ex, "ack", json.Length);
            return false;
        }
        catch (InvalidProtocolBufferException ex)
        {
            _logger.ChirpstackProtoSchemaMismatch(ex, "ack");
            return false;
        }

        message = new AckMessage
        {
            QueueItemId = Guid.Parse(ack.QueueItemId),
            DevEui = DevEui.Parse(ack.DeviceInfo.DevEui),
            Acknowledged = ack.Acknowledged,
            DateTime = ack.Time.ToDateTime(),
        };
        return true;
    }
}
