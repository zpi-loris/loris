using Loris.Data;
using Loris.Models;
using Loris.Protocol;
using Microsoft.AspNetCore.Mvc.Testing;

namespace loris.IntegrationTests.Helpers;

public static class SeedingHelpers
{
    public static async Task SeedDevicesAsync(
        WebApplicationFactory<Program> factory,
        params Device[] devices
    )
    {
        using var scope = factory.Services.CreateScope();
        var ctx = scope.ServiceProvider.GetRequiredService<LorisDbContext>();
        ctx.Devices.AddRange(devices);
        await ctx.SaveChangesAsync(CancellationToken.None);
    }

    public static Device CreateDevice(
        DeviceStatus status = DeviceStatus.ACTIVE,
        string devEui = "1122AABBCCDDEEFF",
        string friendlyName = "loris_friendly",
        string deviceName = "loris_sample",
        bool withCapabilities = false
    )
    {
        var device = new Device
        {
            DeviceName = deviceName,
            DevEui = DevEui.Parse(devEui),
            FriendlyName = friendlyName,
            LastSeen = DateTime.UtcNow,
            DeviceStatus = status,
        };

        if (withCapabilities)
        {
            device.Sensors.Add(
                new Loris.Models.Sensor
                {
                    DeviceSensorId = 1,
                    Name = "env_temp_sensor",
                    Description = string.Empty,
                    ValueType = SensorValueType.Float,
                    Semantics = SensorSemantics.Temperature,
                    Unit = "C",
                }
            );
            device.Functions.Add(
                new Loris.Models.Function
                {
                    DeviceFunctionId = 2,
                    Name = "set_led_green",
                    Description = "Brightness: 0-100",
                    ArgType = FuncArgType.Int,
                }
            );
        }

        return device;
    }
}
