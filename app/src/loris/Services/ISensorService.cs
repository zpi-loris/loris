using Loris.Contracts.Sensor;
using Loris.Results;

namespace Loris.Services;

public interface ISensorService
{
    public Task<Result<IEnumerable<SensorReadingResponse>>> GetSensorReadings(
        Guid sensorId,
        DateTime from,
        DateTime to,
        CancellationToken ct = default
    );

    public Task<Result<IEnumerable<SensorReadingAverageResponse>>> GetSensorReadingsAverage(
        Guid sensorId,
        DateTime from,
        DateTime to,
        TimeSpan timeInterval,
        CancellationToken ct = default
    );
}
