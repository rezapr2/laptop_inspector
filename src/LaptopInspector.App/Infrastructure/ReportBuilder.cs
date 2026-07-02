using LaptopInspector.Core.Abstractions;
using LaptopInspector.Core.Models;

namespace LaptopInspector.App.Infrastructure;

/// <summary>
/// Gathers fresh hardware data, folds in the session's checklist and diagnostic
/// results, computes the health score and returns the report object the
/// exporters consume.
/// </summary>
public sealed class ReportBuilder : IReportBuilder
{
    private readonly ISystemInfoService _systemInfo;
    private readonly IBatteryService _battery;
    private readonly IStorageService _storage;
    private readonly INetworkService _network;
    private readonly IDeviceHealthService _deviceHealth;
    private readonly ISensorService _sensors;
    private readonly IHealthScoreService _healthScore;
    private readonly IInspectionSession _session;

    public ReportBuilder(
        ISystemInfoService systemInfo,
        IBatteryService battery,
        IStorageService storage,
        INetworkService network,
        IDeviceHealthService deviceHealth,
        ISensorService sensors,
        IHealthScoreService healthScore,
        IInspectionSession session)
    {
        _systemInfo = systemInfo;
        _battery = battery;
        _storage = storage;
        _network = network;
        _deviceHealth = deviceHealth;
        _sensors = sensors;
        _healthScore = healthScore;
        _session = session;
    }

    public async Task<InspectionReport> BuildAsync(CancellationToken cancellationToken = default)
    {
        var system = await _systemInfo.GetSystemInfoAsync(cancellationToken).ConfigureAwait(false);
        var battery = await _battery.GetBatteryInfoAsync(cancellationToken).ConfigureAwait(false);
        var storage = await _storage.GetStorageDevicesAsync(cancellationToken).ConfigureAwait(false);
        var network = await _network.GetAdaptersAsync(cancellationToken).ConfigureAwait(false);
        var devices = await _deviceHealth.GetDevicesAsync(cancellationToken).ConfigureAwait(false);
        var sensors = _sensors.ReadAll();
        var checklist = _session.Checklist.ToList();

        var health = _healthScore.Calculate(
            battery, storage, sensors, system.Memory, system.Windows, devices, checklist);

        return new InspectionReport
        {
            InspectorName = _session.InspectorName,
            PhotoPath = _session.PhotoPath,
            System = system,
            Battery = battery,
            Storage = storage,
            Network = network,
            DeviceIssues = devices.Where(d => d.HasProblem).ToList(),
            Sensors = sensors,
            Diagnostics = _session.DiagnosticResults.Values.ToList(),
            Checklist = checklist,
            Health = health,
        };
    }
}
