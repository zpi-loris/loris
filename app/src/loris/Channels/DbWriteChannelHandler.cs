using System.Text.Json;
using Loris.Automations;
using Loris.Automations.Triggers;
using Loris.Data;
using Loris.Extensions;
using Loris.Logging;
using Loris.Messages.Database;
using Loris.Models;
using Loris.Protocol;
using Loris.Results;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Moniker;
using Function = Loris.Models.Function;
using Sensor = Loris.Models.Sensor;

namespace Loris.Channels;

public class DbWriteChannelHandler(
    ILogger<DbWriteChannelHandler> logger,
    IDbContextFactory<LorisDbContext> ctxFactory,
    IOptions<JsonOptions> jsonOptions
) : IDbWriteChannelHandler
{
    private readonly ILogger<DbWriteChannelHandler> _logger = logger;
    private readonly IDbContextFactory<LorisDbContext> _ctxFactory = ctxFactory;
    private readonly JsonSerializerOptions _jsonOptions = jsonOptions.Value.JsonSerializerOptions;

    public Task HandleAsync(IDbWriteMessage message, CancellationToken stoppingToken)
    {
        return message switch
        {
            ReportWriteMessage sensorMessage => HandleReport(
                sensorMessage.SensorId,
                sensorMessage.DevEui,
                sensorMessage.Report,
                sensorMessage.DateTime,
                stoppingToken
            ),
            CapabilitiesWriteMessage capabilitiesMessage => HandleCapabilities(
                capabilitiesMessage.DevEui,
                capabilitiesMessage.Capabilities,
                capabilitiesMessage.DateTime,
                stoppingToken
            ),
            PingWriteMessage pingMessage => HandlePing(
                pingMessage.DevEui,
                pingMessage.DateTime,
                stoppingToken
            ),
            AutomationLogWriteMessage automationLogWriteMessage => HandleAutomationLogWrite(
                automationLogWriteMessage.AutomationId,
                automationLogWriteMessage.TriggerKey,
                automationLogWriteMessage.ConditionsMet,
                automationLogWriteMessage.ActionsResults,
                automationLogWriteMessage.Time,
                stoppingToken
            ),
            _ => Task.CompletedTask,
        };
    }

    // TODO ANALYZE THIS FUNCTION, IF IT ADHERES TO
    // THE DEVEUI / DEVICE ID LOGIC
    private async Task HandleCapabilities(
        DevEui devEui,
        Capabilities capabilities,
        DateTime dateTime,
        CancellationToken stoppingToken
    )
    {
        using var ctx = await _ctxFactory.CreateDbContextAsync(stoppingToken);

        // check if the device already exists
        if (await ctx.TryBumpDeviceAsync(devEui, dateTime, stoppingToken))
        {
            _logger.DeviceAlreadyExists(devEui, dateTime);

            // if a device exists, we need to ensure that it is in a PENDING status
            // because it sends capabilities after all. It could be in DISCONNECTED status by user intervention
            // or in any other and a device bug forced it to start send capabilities again.
            var device = await ctx.Devices.FirstAsync(d => d.DevEui == devEui, stoppingToken);
            if (device.DeviceStatus != DeviceStatus.PENDING)
            {
                _logger.ForcedToPending(devEui, device.DeviceStatus);
                device.DeviceStatus = DeviceStatus.PENDING;
                await ctx.SaveChangesAsync(CancellationToken.None);
            }

            // early return since the device already exists
            return;
        }

        var newDevice = new Device()
        {
            DevEui = devEui,
            DeviceName = capabilities.DeviceName,
            FriendlyName = $"{NameGenerator.GenerateMoniker()}{DateTime.Now:HHmmss}",
            LastSeen = dateTime,
            DeviceStatus = DeviceStatus.PENDING,
        };

        foreach (var sensor in capabilities.Sensors)
        {
            newDevice.Sensors.Add(Sensor.FromProto(newDevice.DeviceId, sensor));
        }

        foreach (var function in capabilities.Functions)
        {
            newDevice.Functions.Add(Function.FromProto(newDevice.DeviceId, function));
        }

        _logger.NewDeviceAdded(devEui, newDevice.Sensors.Count, newDevice.Functions.Count);

        ctx.Devices.Add(newDevice);
        await ctx.SaveChangesAsync(stoppingToken);
    }

    private async Task HandleReport(
        Guid sensorId,
        DevEui devEui,
        Report report,
        DateTime dateTime,
        CancellationToken stoppingToken
    )
    {
        using var ctx = await _ctxFactory.CreateDbContextAsync(stoppingToken);

        if (!await ctx.TryBumpDeviceAsync(devEui, dateTime, stoppingToken))
        {
            _logger.DeviceNotFound(devEui, dateTime);
            return;
        }

        ctx.SensorReadings.Add(SensorReading.FromProto(sensorId, dateTime, report));
        await ctx.SaveChangesAsync(stoppingToken);
    }

    private async Task HandlePing(DevEui devEui, DateTime dateTime, CancellationToken stoppingToken)
    {
        using var ctx = await _ctxFactory.CreateDbContextAsync(stoppingToken);
        await ctx.TryBumpDeviceAsync(devEui, dateTime, stoppingToken);
    }

    private async Task HandleAutomationLogWrite(
        Guid automationId,
        int triggerKey,
        Dictionary<int, bool> conditionMetDict,
        Dictionary<int, Result>? actionResultDict,
        DateTime time,
        CancellationToken stoppingToken
    )
    {
        using var ctx = await _ctxFactory.CreateDbContextAsync(stoppingToken);
        var automation = await ctx.Automations.FindAsync(
            [automationId],
            cancellationToken: stoppingToken
        );
        if (automation is null)
        {
            _logger.AutomationNotFound(automationId);
            return;
        }

        var trigger = JsonSerializer.Serialize(
            automation.DeserializeTriggers(_jsonOptions).First(kv => kv.Key == triggerKey).Value,
            _jsonOptions
        );
        var metConditions = automation
            .DeserializeConditions(_jsonOptions)
            .Select(kv => new MetCondition
            {
                Condition = JsonSerializer.Serialize(kv.Value, _jsonOptions),
                Met = conditionMetDict[kv.Key],
            })
            .ToList();
        var KeyValueActions = automation.DeserializeActions(_jsonOptions);

        var logs = new List<AutomationLog>(KeyValueActions.Length);
        foreach (var (key, action) in KeyValueActions)
        {
            var automationLog = new AutomationLog
            {
                Time = time,
                Trigger = trigger,
                MetConditions = metConditions,
                Action = JsonSerializer.Serialize(action, _jsonOptions),
            };

            if (actionResultDict is not null)
            {
                var result = actionResultDict[key];
                automationLog.Succeed = result.IsSuccess;
                if (!result.IsSuccess)
                {
                    automationLog.Error = result.Error.Description;
                }
            }

            logs.Add(automationLog);
        }

        ctx.AutomationLogs.AddRange(logs);
        await ctx.SaveChangesAsync(CancellationToken.None);
    }
}
