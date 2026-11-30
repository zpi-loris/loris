using System.Net;
using Loris.Contracts.Sensor;
using Loris.Data;
using loris.IntegrationTests.Extensions;
using Loris.Models;
using Loris.Protocol;
using Loris.Results;
using static loris.IntegrationTests.Helpers.SeedingHelpers;

namespace loris.IntegrationTests.Controllers;

[Collection(LorisApplicationFactory.CollectionKey)]
public sealed class SensorsControllerTests(LorisApplicationFactory timescaleDbApplicationFactory)
    : IAsyncLifetime
{
    private readonly LorisApplicationFactory _appFactory = timescaleDbApplicationFactory;

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public async ValueTask DisposeAsync()
    {
        await _appFactory.ResetDatabaseAsync();
        ((FakeStateCache)_appFactory.Services.GetRequiredService<IStateCache>()).Clear();
    }

    private string GetTokenFor(Role role) => _appFactory.GetTokenFor(role);
    [Fact]
    public async Task Get_GetReadings_ReturnsSensorReadingResponseListWhenDataExistsInRange()
    {
        // Arrange
        var device = CreateDevice(
            status: DeviceStatus.ACTIVE,
            devEui: "1122AABBCCDDEEFF",
            friendlyName: "loris_friendly_1",
            deviceName: "loris_sample_1"
        );
        var sensor = new Loris.Models.Sensor
        {
            DeviceSensorId = 10,
            Name = "Testing sensor",
            Description = "This tests the numeric sensor",
            Unit = "%",
            ValueType = SensorValueType.Float,
            Semantics = SensorSemantics.Humidity,
        };
        device.Sensors.Add(sensor);

        var baseTime = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        sensor.SensorReadings.Add(new SensorReading { Time = baseTime, FloatValue = 42.5f });
        sensor.SensorReadings.Add(
            new SensorReading { Time = baseTime.AddHours(1), FloatValue = 55.3f }
        );
        sensor.SensorReadings.Add(
            new SensorReading { Time = baseTime.AddHours(2), FloatValue = 61.25f }
        );
        await SeedDevicesAsync(_appFactory, device);

        var jsonOptions = _appFactory.GetJsonOptions();
        var client = _appFactory.CreateClient().AuthenticateWith(GetTokenFor(Role.Admin));
        var from = Uri.EscapeDataString(baseTime.ToString("O"));
        var to = Uri.EscapeDataString(baseTime.AddHours(3).ToString("O"));

        // Act
        var httpResponse = await client.GetAsync(
            $"/api/sensors/{sensor.SensorId}/readings?from={from}&to={to}",
            CancellationToken.None
        );
        var readingResponses = await httpResponse.Content.ReadFromJsonAsync<
            IEnumerable<SensorReadingResponse>
        >(jsonOptions, CancellationToken.None);

        // Assert
        httpResponse.EnsureSuccessStatusCode();
        Assert.NotNull(readingResponses);
        var orderedExpected = sensor.SensorReadings.OrderBy(r => r.Time).ToList();
        var orderedActual = readingResponses.OrderBy(r => r.Time).ToList();
        Assert.Equal(orderedExpected.Count, orderedActual.Count);
        Assert.All(
            orderedExpected.Zip(orderedActual),
            pair => Assert.Equal(pair.First.FloatValue, pair.Second.Value)
        );
    }
    [Fact]
    public void Test1()
    {
        Assert.True(true);
    }
}
