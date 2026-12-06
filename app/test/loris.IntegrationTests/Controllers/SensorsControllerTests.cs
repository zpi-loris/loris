using System.Net;
using Loris.Contracts.Sensor;
using Loris.Data;
using Loris.IntegrationTests.Extensions;
using Loris.IntegrationTests.Fakes;
using Loris.Models;
using Loris.Protocol;
using Loris.Results;
using static Loris.IntegrationTests.Helpers.SeedingHelpers;

namespace Loris.IntegrationTests.Controllers;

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

    //NOTE: ======================================================================================
    //
    // Keep in mind that in various tests that use Sensors with value types of Float,
    // There is a risk that deserialization will handle 50.0f as int, becuase from
    // json, there is simply a 50 value. We need to always check ints and floats for floatValueType
    //
    //NOTE: ======================================================================================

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
    public async Task Get_GetReadings_ReturnsSensorReadingResponseListWhenQueryParametersOmitted()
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
            Name = "Default range sensor",
            Description = "Tests omitted from and to query parameters",
            Unit = "C",
            ValueType = SensorValueType.Int,
            Semantics = SensorSemantics.Temperature,
        };
        device.Sensors.Add(sensor);

        var recentTime = DateTime.UtcNow.AddHours(-2);
        sensor.SensorReadings.Add(new SensorReading { Time = recentTime, IntValue = 22 });
        await SeedDevicesAsync(_appFactory, device);

        var jsonOptions = _appFactory.GetJsonOptions();
        var client = _appFactory.CreateClient().AuthenticateWith(GetTokenFor(Role.Admin));

        // Act
        var httpResponse = await client.GetAsync(
            $"/api/sensors/{sensor.SensorId}/readings",
            CancellationToken.None
        );
        var readingResponses = await httpResponse.Content.ReadFromJsonAsync<
            IEnumerable<SensorReadingResponse>
        >(jsonOptions, CancellationToken.None);

        // Assert
        httpResponse.EnsureSuccessStatusCode();
        Assert.NotNull(readingResponses);
        var reading = Assert.Single(readingResponses);
        Assert.Equal(22, reading.Value);
    }

    [Fact]
    public async Task Get_GetReadings_ReturnsEmptyListWhenDateRangeIsOutsideSensorData()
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
            Description = "Tests out-of-range query",
            Unit = "%",
            ValueType = SensorValueType.Float,
            Semantics = SensorSemantics.Humidity,
        };
        device.Sensors.Add(sensor);

        var seededTime = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        sensor.SensorReadings.Add(new SensorReading { Time = seededTime, FloatValue = 50.0f });
        await SeedDevicesAsync(_appFactory, device);

        var jsonOptions = _appFactory.GetJsonOptions();
        var client = _appFactory.CreateClient().AuthenticateWith(GetTokenFor(Role.Admin));
        var from = Uri.EscapeDataString(seededTime.AddDays(5).ToString("O"));
        var to = Uri.EscapeDataString(seededTime.AddDays(6).ToString("O"));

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
        Assert.Empty(readingResponses);
    }

    [Fact]
    public async Task Get_GetReadings_ReturnsNotFoundWhenSensorDoesNotExist()
    {
        // Arrange
        var nonExistentId = Guid.NewGuid();
        var jsonOptions = _appFactory.GetJsonOptions();
        var client = _appFactory.CreateClient().AuthenticateWith(GetTokenFor(Role.Admin));
        var from = Uri.EscapeDataString(DateTime.UtcNow.AddDays(-1).ToString("O"));
        var to = Uri.EscapeDataString(DateTime.UtcNow.ToString("O"));

        // Act
        var httpResponse = await client.GetAsync(
            $"/api/sensors/{nonExistentId}/readings?from={from}&to={to}",
            CancellationToken.None
        );
        var problem = await httpResponse.Content.ReadFromJsonAsync<ResultProblemDetails>(
            jsonOptions,
            CancellationToken.None
        );

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, httpResponse.StatusCode);
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.NotFound, problem.Status);
    }

    [Fact]
    public async Task Get_GetNumericReadingsAverage_ReturnsAccurateBucketedAveragesWhenDataExists()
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
            Name = "Temperature sensor",
            Description = "Tests bucketed average calculations",
            Unit = "C",
            ValueType = SensorValueType.Float,
            Semantics = SensorSemantics.Temperature,
        };
        device.Sensors.Add(sensor);

        var bucketStart = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        // Bucket 1:
        // 12:00 - 12:10:
        // values 10, 20, 30,
        // avg 20, min 10, max 30, count 3
        sensor.SensorReadings.Add(
            new SensorReading { Time = bucketStart.AddMinutes(1), FloatValue = 10.0f }
        );
        sensor.SensorReadings.Add(
            new SensorReading { Time = bucketStart.AddMinutes(4), FloatValue = 20.0f }
        );
        sensor.SensorReadings.Add(
            new SensorReading { Time = bucketStart.AddMinutes(8), FloatValue = 30.0f }
        );
        // Bucket 2
        // 12:10 - 12:20
        // values 40, 60
        // avg 50, min 40, max 60, count 2
        sensor.SensorReadings.Add(
            new SensorReading { Time = bucketStart.AddMinutes(12), FloatValue = 40.0f }
        );
        sensor.SensorReadings.Add(
            new SensorReading { Time = bucketStart.AddMinutes(17), FloatValue = 60.0f }
        );
        await SeedDevicesAsync(_appFactory, device);

        var jsonOptions = _appFactory.GetJsonOptions();
        var client = _appFactory.CreateClient().AuthenticateWith(GetTokenFor(Role.Admin));
        var from = Uri.EscapeDataString(bucketStart.ToString("O"));
        var to = Uri.EscapeDataString(bucketStart.AddMinutes(20).ToString("O"));
        var interval = Uri.EscapeDataString(TimeSpan.FromMinutes(10).ToString());

        // Act
        var httpResponse = await client.GetAsync(
            $"/api/sensors/{sensor.SensorId}/readings-average?from={from}&to={to}&interval={interval}",
            CancellationToken.None
        );
        var averageResponses = await httpResponse.Content.ReadFromJsonAsync<
            IEnumerable<SensorReadingAverageResponse>
        >(jsonOptions, CancellationToken.None);

        // Assert
        httpResponse.EnsureSuccessStatusCode();
        Assert.NotNull(averageResponses);
        var buckets = averageResponses.OrderBy(b => b.Time).ToList();
        Assert.Equal(2, buckets.Count);

        Assert.Equal(bucketStart, buckets[0].Time);
        Assert.Equal(20.0f, Convert.ToSingle(buckets[0].Average));
        Assert.Equal(10.0f, Convert.ToSingle(buckets[0].Min));
        Assert.Equal(30.0f, Convert.ToSingle(buckets[0].Max));
        Assert.Equal(3, buckets[0].Count);

        Assert.Equal(bucketStart.AddMinutes(10), buckets[1].Time);
        Assert.Equal(50.0f, Convert.ToSingle(buckets[1].Average));
        Assert.Equal(40.0f, Convert.ToSingle(buckets[1].Min));
        Assert.Equal(60.0f, Convert.ToSingle(buckets[1].Max));
        Assert.Equal(2, buckets[1].Count);
    }

    ///<summary>
    /// By default the time interval in averaged readings is 5min when ommited in the query string
    ///</summary>
    [Fact]
    public async Task Get_GetNumericReadingsAverage_ReturnsAveragesWhenQueryParametersOmitted()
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
            Name = "Default interval sensor",
            Description = "Tests omitted from, to, and interval query parameters",
            Unit = "C",
            ValueType = SensorValueType.Float,
            Semantics = SensorSemantics.Temperature,
        };
        device.Sensors.Add(sensor);

        var now = DateTime.UtcNow;
        var bucketAligned = new DateTime(
            now.Year,
            now.Month,
            now.Day,
            now.Hour,
            now.Minute / 5 * 5, // makes last multiple of 5
            0,
            DateTimeKind.Utc
        ).AddMinutes(-10);

        sensor.SensorReadings.Add(
            new SensorReading { Time = bucketAligned.AddMinutes(1), FloatValue = 15.0f }
        );
        sensor.SensorReadings.Add(
            new SensorReading { Time = bucketAligned.AddMinutes(3), FloatValue = 25.0f }
        );
        await SeedDevicesAsync(_appFactory, device);

        var jsonOptions = _appFactory.GetJsonOptions();
        var client = _appFactory.CreateClient().AuthenticateWith(GetTokenFor(Role.Admin));

        // Act
        var httpResponse = await client.GetAsync(
            $"/api/sensors/{sensor.SensorId}/readings-average",
            CancellationToken.None
        );
        var averageResponses = await httpResponse.Content.ReadFromJsonAsync<
            IEnumerable<SensorReadingAverageResponse>
        >(jsonOptions, CancellationToken.None);

        // Assert
        httpResponse.EnsureSuccessStatusCode();
        Assert.NotNull(averageResponses);
        var bucket = Assert.Single(averageResponses);
        Assert.Equal(20.0f, Convert.ToSingle(bucket.Average));
        Assert.Equal(15.0f, Convert.ToSingle(bucket.Min));
        Assert.Equal(25.0f, Convert.ToSingle(bucket.Max));
        Assert.Equal(2, bucket.Count);
    }

    [Fact]
    public async Task Get_GetNumericReadingsAverage_ReturnsEmptyListWhenDateRangeIsOutsideSensorData()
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
            Name = "Temperature sensor",
            Description = "Tests out-of-range average query",
            Unit = "C",
            ValueType = SensorValueType.Float,
            Semantics = SensorSemantics.Temperature,
        };
        device.Sensors.Add(sensor);

        var seededTime = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        sensor.SensorReadings.Add(new SensorReading { Time = seededTime, FloatValue = 21.5f });
        await SeedDevicesAsync(_appFactory, device);

        var jsonOptions = _appFactory.GetJsonOptions();
        var client = _appFactory.CreateClient().AuthenticateWith(GetTokenFor(Role.Admin));
        var from = Uri.EscapeDataString(seededTime.AddDays(5).ToString("O"));
        var to = Uri.EscapeDataString(seededTime.AddDays(6).ToString("O"));
        var interval = Uri.EscapeDataString(TimeSpan.FromMinutes(5).ToString());

        // Act
        var httpResponse = await client.GetAsync(
            $"/api/sensors/{sensor.SensorId}/readings-average?from={from}&to={to}&interval={interval}",
            CancellationToken.None
        );
        var averageResponses = await httpResponse.Content.ReadFromJsonAsync<
            IEnumerable<SensorReadingAverageResponse>
        >(jsonOptions, CancellationToken.None);

        // Assert
        httpResponse.EnsureSuccessStatusCode();
        Assert.NotNull(averageResponses);
        Assert.Empty(averageResponses);
    }

    [Fact]
    public async Task Get_GetNumericReadingsAverage_ReturnsNotFoundWhenSensorDoesNotExist()
    {
        // Arrange
        var nonExistentId = Guid.NewGuid();
        var jsonOptions = _appFactory.GetJsonOptions();
        var client = _appFactory.CreateClient().AuthenticateWith(GetTokenFor(Role.Admin));
        var from = Uri.EscapeDataString(DateTime.UtcNow.AddDays(-1).ToString("O"));
        var to = Uri.EscapeDataString(DateTime.UtcNow.ToString("O"));
        var interval = Uri.EscapeDataString(TimeSpan.FromMinutes(5).ToString());

        // Act
        var httpResponse = await client.GetAsync(
            $"/api/sensors/{nonExistentId}/readings-average?from={from}&to={to}&interval={interval}",
            CancellationToken.None
        );
        var problem = await httpResponse.Content.ReadFromJsonAsync<ResultProblemDetails>(
            jsonOptions,
            CancellationToken.None
        );

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, httpResponse.StatusCode);
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.NotFound, problem.Status);
    }

    [Theory]
    [InlineData(SensorValueType.Bool)]
    [InlineData(SensorValueType.Text)]
    public async Task Get_GetNumericReadingsAverage_ReturnsBadRequestWhenSensorIsNotNumeric(
        SensorValueType valueType
    )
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
            Name = "Non-numeric sensor",
            Description = "Tests 400 Bad Request on non-numeric sensor",
            Unit = null,
            ValueType = valueType,
            Semantics = SensorSemantics.Universal,
        };
        device.Sensors.Add(sensor);

        var seededTime = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        sensor.SensorReadings.Add(
            valueType == SensorValueType.Bool
                ? new SensorReading { Time = seededTime, BoolValue = true }
                : new SensorReading { Time = seededTime, StringValue = "OPEN" }
        );
        await SeedDevicesAsync(_appFactory, device);

        var jsonOptions = _appFactory.GetJsonOptions();
        var client = _appFactory.CreateClient().AuthenticateWith(GetTokenFor(Role.Admin));
        var from = Uri.EscapeDataString(seededTime.AddHours(-1).ToString("O"));
        var to = Uri.EscapeDataString(seededTime.AddHours(1).ToString("O"));
        var interval = Uri.EscapeDataString(TimeSpan.FromMinutes(5).ToString());

        // Act
        var httpResponse = await client.GetAsync(
            $"/api/sensors/{sensor.SensorId}/readings-average?from={from}&to={to}&interval={interval}",
            CancellationToken.None
        );
        var problem = await httpResponse.Content.ReadFromJsonAsync<ResultProblemDetails>(
            jsonOptions,
            CancellationToken.None
        );

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, httpResponse.StatusCode);
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.BadRequest, problem.Status);
    }
}
