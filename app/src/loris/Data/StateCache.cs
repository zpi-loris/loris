using System.Diagnostics.CodeAnalysis;
using Loris.Models;
using Loris.Protocol;

namespace Loris.Data;

public sealed class StateCache : IStateCache
{
    private readonly Dictionary<DevEui, Device> _devEuiToDevice = [];
    private readonly Dictionary<Guid, DevEui> _deviceToDevEui = [];
    private readonly Dictionary<(DevEui, int), Models.Sensor> _sensorMapping = [];
    private readonly Dictionary<Guid, SensorReading> _lastReadings = [];

    public Device this[DevEui devEui]
    {
        get => _devEuiToDevice[devEui];
        set
        {
            // check if some device (value) already points to some devEUI
            if (_deviceToDevEui.TryGetValue(value.DeviceId, out var existingDevEui))
            {
                if (devEui != existingDevEui)
                {
                    UpdateReplaced(devEui, existingDevEui);
                }
            }

            // prevents from memory leak on disconnected devices
            if (value.DeviceStatus == DeviceStatus.DISCONNECTED)
            {
                var sensorCacheKeys = _sensorMapping.Keys.Where(k => k.Item1 == value.DevEui);
                foreach (var key in sensorCacheKeys)
                {
                    _sensorMapping.Remove(key);
                }
            }

            // actual cache updates
            {
                // deviceId => devEui mapping
                _deviceToDevEui[value.DeviceId] = devEui;
                // devEui => device mapping
                _devEuiToDevice[devEui] = value;
            }
        }
    }

    private void UpdateReplaced(DevEui @new, DevEui old)
    {
        _devEuiToDevice.Remove(old);

        // replace the sensor mapping with wrong devEUI
        var oldDevEuiKeys = _sensorMapping.Keys.Where(k => k.Item1 == old);
        foreach (var (_, deviceSensorId) in oldDevEuiKeys)
        {
            var sensor = _sensorMapping[(old, deviceSensorId)];
            _sensorMapping.Remove((old, deviceSensorId));
            _sensorMapping[(@new, deviceSensorId)] = sensor;
        }
    }

    public Models.Sensor this[(DevEui devEui, int deviceSensorId) sensorMapping]
    {
        get => _sensorMapping[sensorMapping];
        set => _sensorMapping[sensorMapping] = value;
    }

    public DevEui this[Guid deviceId]
    {
        get => _deviceToDevEui[deviceId];
    }

    public void AddOrUpdateReading(Guid sensorId, Report report, DateTime datetime) =>
        _lastReadings[sensorId] = SensorReading.FromProto(sensorId, datetime, report);

    public void AddOrUpdateReading(SensorReading reading) =>
        _lastReadings[reading.SensorId] = reading;

    public bool TryGetDevice(DevEui devEui, [MaybeNullWhen(false)] out Device device)
    {
        return _devEuiToDevice.TryGetValue(devEui, out device);
    }

    public bool TryGetSensor(
        DevEui devEui,
        int deviceSensorId,
        [MaybeNullWhen(false)] out Models.Sensor sensor
    ) => _sensorMapping.TryGetValue((devEui, deviceSensorId), out sensor);

    public bool TryGetSensorLastReading(
        Guid sensorId,
        [MaybeNullWhen(false)] out SensorReading reading
    ) => _lastReadings.TryGetValue(sensorId, out reading);

    public bool Remove(Guid deviceId)
    {
        if (!_deviceToDevEui.TryGetValue(deviceId, out var devEui))
            return false;

        _deviceToDevEui.Remove(deviceId);
        _devEuiToDevice.Remove(devEui);

        var keysToRemove = _sensorMapping.Keys.Where(pair => pair.Item1 == devEui).ToList();
        foreach (var key in keysToRemove)
        {
            _sensorMapping.Remove(key);
        }
        return true;
    }
}
