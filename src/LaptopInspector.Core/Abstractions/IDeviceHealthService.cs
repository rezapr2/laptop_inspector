using LaptopInspector.Core.Models;

namespace LaptopInspector.Core.Abstractions;

/// <summary>Scans PnP devices for missing drivers / error states (Device Manager health).</summary>
public interface IDeviceHealthService
{
    Task<IReadOnlyList<DeviceHealthEntry>> GetDevicesAsync(
        CancellationToken cancellationToken = default);

    /// <summary>Returns only devices that currently report a problem.</summary>
    Task<IReadOnlyList<DeviceHealthEntry>> GetProblemDevicesAsync(
        CancellationToken cancellationToken = default);
}
