using System.Runtime.Versioning;
using LaptopInspector.Core.Abstractions;
using LaptopInspector.Core.Models;
using LaptopInspector.Core.Services.Wmi;
using Microsoft.Extensions.Logging;

namespace LaptopInspector.Core.Services;

/// <summary>
/// "Device Manager health" scan using <c>Win32_PnPEntity.ConfigManagerErrorCode</c>.
/// Any non-zero code corresponds to the yellow-triangle problem devices the
/// user sees in Device Manager (missing driver, disabled, resource conflict…).
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class DeviceHealthService : IDeviceHealthService
{
    private readonly ILogger<DeviceHealthService> _logger;

    public DeviceHealthService(ILogger<DeviceHealthService> logger) => _logger = logger;

    public Task<IReadOnlyList<DeviceHealthEntry>> GetDevicesAsync(
        CancellationToken cancellationToken = default)
        => Task.Run(() => ReadDevices(), cancellationToken);

    public async Task<IReadOnlyList<DeviceHealthEntry>> GetProblemDevicesAsync(
        CancellationToken cancellationToken = default)
    {
        var all = await GetDevicesAsync(cancellationToken).ConfigureAwait(false);
        return all.Where(d => d.HasProblem).ToList();
    }

    private IReadOnlyList<DeviceHealthEntry> ReadDevices()
    {
        var entries = new List<DeviceHealthEntry>();
        try
        {
            foreach (var d in WmiHelper.Query(
                "SELECT Name, PNPClass, Status, ConfigManagerErrorCode FROM Win32_PnPEntity"))
            {
                var code = d.GetInt("ConfigManagerErrorCode");
                entries.Add(new DeviceHealthEntry
                {
                    Name = d.GetString("Name"),
                    DeviceClass = d.GetString("PNPClass"),
                    Status = d.GetString("Status"),
                    ErrorCode = code,
                    ProblemDescription = DescribeError(code),
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Device health scan failed.");
        }

        return entries;
    }

    /// <summary>Maps common Configuration-Manager error codes to readable text.</summary>
    private static string DescribeError(int code) => code switch
    {
        0 => "Working properly",
        1 => "Not configured correctly",
        10 => "Cannot start",
        18 => "Reinstall the drivers",
        22 => "Disabled",
        28 => "Drivers not installed",
        31 => "Not working properly (driver problem)",
        43 => "Reported problems (device stopped)",
        45 => "Not connected",
        _ => $"Error code {code}",
    };
}
