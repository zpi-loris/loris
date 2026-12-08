using Google.Protobuf;
using Loris.Models;
using Loris.Protocol;

namespace Loris.Logging;

public static partial class IngestionLogging
{
    [LoggerMessage(
        EventId = 1000,
        EventName = nameof(ConnectingToBroker),
        Level = LogLevel.Information,
        Message = "Trying to connect to mqtt://{Host}:{Port}"
    )]
    public static partial void ConnectingToBroker(this ILogger logger, string host, int port);

    [LoggerMessage(
        EventId = 1001,
        EventName = nameof(ClientConnected),
        Level = LogLevel.Information,
        Message = "Connected to MQTT broker at mqtt://{Host}:{Port}"
    )]
    public static partial void ClientConnected(this ILogger logger, string host, int port);

    [LoggerMessage(
        EventId = 1002,
        EventName = nameof(UplinkReceived),
        Level = LogLevel.Debug,
        Message = "Uplink received on {Topic}: {Uplink}"
    )]
    public static partial void UplinkReceived(this ILogger logger, string topic, Uplink uplink);

    [LoggerMessage(
        EventId = 1003,
        EventName = nameof(LorisUplinkProtobufSchemaMismatch),
        Level = LogLevel.Debug,
        Message = "Payload bytes do not match Loris Uplink protobuf schema"
    )]
    public static partial void LorisUplinkProtobufSchemaMismatch(
        this ILogger logger,
        InvalidProtocolBufferException ex
    );

    [LoggerMessage(
        EventId = 1004,
        EventName = nameof(TopicSubscriptionConfigured),
        Level = LogLevel.Debug,
        Message = "Configured MQTT topic filter: {TopicFilter}"
    )]
    public static partial void TopicSubscriptionConfigured(this ILogger logger, string topicFilter);

    [LoggerMessage(
        EventId = 1005,
        EventName = nameof(MessageReceived),
        Level = LogLevel.Debug,
        Message = "Received message on {Topic} ({PayloadLength} bytes)"
    )]
    public static partial void MessageReceived(
        this ILogger logger,
        string topic,
        long payloadLength
    );

    [LoggerMessage(
        EventId = 1006,
        EventName = nameof(StoppingIntegrationService),
        Level = LogLevel.Debug,
        Message = "Stopping Chirpstack MQTT integration background service"
    )]
    public static partial void StoppingIntegrationService(this ILogger logger);

    [LoggerMessage(
        EventId = 1007,
        EventName = nameof(IntegrationDisconnected),
        Level = LogLevel.Warning,
        Message = "mqtt://{Host}:{Port} disconnected"
    )]
    public static partial void IntegrationDisconnected(this ILogger logger, string host, int port);

    [LoggerMessage(
        EventId = 1008,
        EventName = nameof(PayloadUtf8DecodingFailed),
        Level = LogLevel.Warning,
        Message = "Failed to decode integration payload: Invalid UTF-8 sequence (Length: {PayloadLength} bytes)"
    )]
    public static partial void PayloadUtf8DecodingFailed(
        this ILogger logger,
        Exception ex,
        long payloadLength
    );

    [LoggerMessage(
        EventId = 1009,
        EventName = nameof(ChirpstackEventJsonParsingFailed),
        Level = LogLevel.Warning,
        Message = "Failed to parse ChirpStack {Event} payload: Content is not valid JSON (Length: {PayloadLength} bytes)"
    )]
    public static partial void ChirpstackEventJsonParsingFailed(
        this ILogger logger,
        InvalidJsonException ex,
        string @event,
        long payloadLength
    );

    [LoggerMessage(
        EventId = 1010,
        EventName = nameof(ChirpstackProtoSchemaMismatch),
        Level = LogLevel.Warning,
        Message = "ChirpStack JSON payload does not match {Event} protobuf schema"
    )]
    public static partial void ChirpstackProtoSchemaMismatch(
        this ILogger logger,
        InvalidProtocolBufferException ex,
        string @event
    );

    [LoggerMessage(
        EventId = 1011,
        EventName = nameof(NoHandlerRegisteredForTopic),
        Level = LogLevel.Warning,
        Message = "No matching route registered for event '{EventName}' on topic {Topic}"
    )]
    public static partial void NoHandlerRegisteredForTopic(
        this ILogger logger,
        string eventName,
        string topic
    );

    [LoggerMessage(
        EventId = 1012,
        EventName = nameof(DevEuiParsingFailed),
        Level = LogLevel.Warning,
        Message = "Failed to parse DevEUI '{DevEui}' from Chirpstack message"
    )]
    public static partial void DevEuiParsingFailed(
        this ILogger logger,
        Exception ex,
        string devEui
    );

    [LoggerMessage(
        EventId = 1013,
        EventName = nameof(IntegrationTimeout),
        Level = LogLevel.Error,
        Message = "mqtt//{Host}:{Port} connection timeout"
    )]
    public static partial void IntegrationTimeout(this ILogger logger, string host, int port);

    [LoggerMessage(
        EventId = 1014,
        EventName = nameof(IntegrationUnreachable),
        Level = LogLevel.Error,
        Message = "mqtt//{Host}:{Port} is unreachable"
    )]
    public static partial void IntegrationUnreachable(this ILogger logger, string host, int port);

    [LoggerMessage(
        EventId = 1015,
        EventName = nameof(AckReceivedForUnknownDevice),
        Level = LogLevel.Information,
        Message = "Received ack for devEui: {DevEui} that is either not connected, deleted or unknown."
    )]
    public static partial void AckReceivedForUnknownDevice(this ILogger logger, DevEui devEui);

    [LoggerMessage(
        EventId = 1016,
        EventName = nameof(BackgroundServiceExceptions),
        Level = LogLevel.Error,
        Message = "{background} operation failed"
    )]
    public static partial void BackgroundServiceExceptions(
        this ILogger logger,
        Exception ex,
        string background
    );

    [LoggerMessage(
        EventId = 1017,
        EventName = nameof(ExhaustedRetryPolicy),
        Level = LogLevel.Information,
        Message = "Downlink {queueItemId} for device {devEui} exhausted retry policy"
    )]
    public static partial void ExhaustedRetryPolicy(
        this ILogger logger,
        Guid queueItemId,
        DevEui devEui
    );

    [LoggerMessage(
        EventId = 1018,
        EventName = nameof(DownlinkAcknowledged),
        Level = LogLevel.Information,
        Message = "Downlink {queueItemId} for device {devEui} Acknowledged"
    )]
    public static partial void DownlinkAcknowledged(
        this ILogger logger,
        Guid queueItemId,
        DevEui devEui
    );

    [LoggerMessage(
        EventId = 1019,
        EventName = nameof(DownlinkRetry),
        Level = LogLevel.Information,
        Message = "Retry for Downlink {queueItemId} for device {devEui}. Left retries: {counter}"
    )]
    public static partial void DownlinkRetry(
        this ILogger logger,
        Guid queueItemId,
        DevEui devEui,
        int counter
    );

    [LoggerMessage(
        EventId = 1020,
        EventName = nameof(DownlinkDeserializationFailed),
        Level = LogLevel.Error,
        Message = "Failed to deserialize enqueued downlink {queueItemId} with exception"
    )]
    public static partial void DownlinkDeserializationFailed(
        this ILogger logger,
        Guid queueItemId,
        Exception ex
    );
}
