using System.Collections.Concurrent;
using LaptopInspector.Core.Abstractions;

namespace LaptopInspector.Core.Diagnostics;

/// <summary>
/// Shared state and services handed to every <see cref="IDiagnosticModule"/>
/// during a run. Provides access to core hardware services plus a scratch
/// bag so modules can publish data for later consumers (e.g. the report).
/// </summary>
public sealed class DiagnosticContext
{
    private readonly ConcurrentDictionary<string, object?> _shared = new();

    public DiagnosticContext(
        ISystemInfoService systemInfo,
        IBatteryService battery,
        IStorageService storage,
        ISensorService sensors,
        INetworkService network,
        IDeviceHealthService deviceHealth)
    {
        SystemInfo = systemInfo;
        Battery = battery;
        Storage = storage;
        Sensors = sensors;
        Network = network;
        DeviceHealth = deviceHealth;
    }

    public ISystemInfoService SystemInfo { get; }
    public IBatteryService Battery { get; }
    public IStorageService Storage { get; }
    public ISensorService Sensors { get; }
    public INetworkService Network { get; }
    public IDeviceHealthService DeviceHealth { get; }

    /// <summary>True when the current process is elevated.</summary>
    public bool IsElevated { get; init; }

    /// <summary>Stores a value for other modules / the report to read later.</summary>
    public void Publish(string key, object? value) => _shared[key] = value;

    /// <summary>Retrieves a previously published value.</summary>
    public T? Get<T>(string key) =>
        _shared.TryGetValue(key, out var value) && value is T typed ? typed : default;
}
