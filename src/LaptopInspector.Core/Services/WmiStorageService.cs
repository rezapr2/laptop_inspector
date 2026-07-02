using System.Runtime.Versioning;
using LaptopInspector.Core.Abstractions;
using LaptopInspector.Core.Models;
using LaptopInspector.Core.Services.Wmi;
using Microsoft.Extensions.Logging;

namespace LaptopInspector.Core.Services;

/// <summary>
/// Enumerates drives via the modern Storage Management provider
/// (<c>root\Microsoft\Windows\Storage</c>) which exposes bus type, media type,
/// SMART health and — through the reliability counters — temperature, power-on
/// hours and wear. Falls back gracefully when a counter is unavailable.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class WmiStorageService : IStorageService
{
    private const string StorageScope = @"root\Microsoft\Windows\Storage";
    private readonly ILogger<WmiStorageService> _logger;

    public WmiStorageService(ILogger<WmiStorageService> logger) => _logger = logger;

    public Task<IReadOnlyList<StorageDevice>> GetStorageDevicesAsync(
        CancellationToken cancellationToken = default)
        => Task.Run(ReadDrives, cancellationToken);

    private IReadOnlyList<StorageDevice> ReadDrives()
    {
        var reliability = ReadReliabilityCounters();
        var devices = new List<StorageDevice>();

        try
        {
            foreach (var disk in WmiHelper.Query(
                "SELECT DeviceId, FriendlyName, Manufacturer, Model, SerialNumber, " +
                "FirmwareVersion, Size, MediaType, BusType, HealthStatus FROM MSFT_PhysicalDisk",
                StorageScope))
            {
                var deviceId = disk.GetString("DeviceId", string.Empty);
                reliability.TryGetValue(deviceId, out var rel);

                devices.Add(new StorageDevice
                {
                    Model = disk.GetString("Model", disk.GetString("FriendlyName")),
                    Manufacturer = disk.GetString("Manufacturer"),
                    SerialNumber = disk.GetString("SerialNumber"),
                    Firmware = disk.GetString("FirmwareVersion"),
                    CapacityBytes = disk.GetLong("Size"),
                    Interface = MapBusType(disk.GetInt("BusType")),
                    MediaType = MapMediaType(disk.GetInt("MediaType")),
                    SmartStatus = MapHealth(disk.GetInt("HealthStatus")),
                    TemperatureCelsius = rel?.Temperature,
                    PowerOnHours = rel?.PowerOnHours,
                    TotalBytesWritten = rel?.TotalBytesWritten,
                    HealthPercent = rel?.Wear is { } wear ? Math.Max(0, 100 - wear) : null,
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "MSFT_PhysicalDisk query failed; falling back to Win32_DiskDrive.");
            return ReadDrivesLegacy();
        }

        return devices.Count > 0 ? devices : ReadDrivesLegacy();
    }

    private sealed record Reliability(double? Temperature, long? PowerOnHours, int? Wear, long? TotalBytesWritten);

    private Dictionary<string, Reliability> ReadReliabilityCounters()
    {
        var map = new Dictionary<string, Reliability>(StringComparer.OrdinalIgnoreCase);
        try
        {
            foreach (var rc in WmiHelper.Query(
                "SELECT DeviceId, Temperature, PowerOnHours, Wear, WriteErrorsTotal FROM MSFT_StorageReliabilityCounter",
                StorageScope))
            {
                var id = rc.GetString("DeviceId", string.Empty);
                var temp = rc.GetLong("Temperature");
                var poh = rc.GetLong("PowerOnHours");
                var wear = rc.GetInt("Wear");
                map[id] = new Reliability(
                    Temperature: temp > 0 ? temp : null,
                    PowerOnHours: poh > 0 ? poh : null,
                    Wear: wear >= 0 ? wear : null,
                    TotalBytesWritten: null); // Requires NVMe SMART log via DeviceIoControl (future module).
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Reliability counters unavailable on this system.");
        }

        return map;
    }

    private IReadOnlyList<StorageDevice> ReadDrivesLegacy()
    {
        var devices = new List<StorageDevice>();
        foreach (var d in WmiHelper.Query(
            "SELECT Model, Manufacturer, SerialNumber, FirmwareRevision, Size, " +
            "InterfaceType, MediaType, Status FROM Win32_DiskDrive"))
        {
            devices.Add(new StorageDevice
            {
                Model = d.GetString("Model"),
                Manufacturer = d.GetString("Manufacturer"),
                SerialNumber = d.GetString("SerialNumber"),
                Firmware = d.GetString("FirmwareRevision"),
                CapacityBytes = d.GetLong("Size"),
                Interface = d.GetString("InterfaceType"),
                MediaType = d.GetString("MediaType").Contains("SSD", StringComparison.OrdinalIgnoreCase)
                    ? StorageMediaType.Ssd
                    : StorageMediaType.Unknown,
                SmartStatus = string.Equals(d.GetString("Status"), "OK", StringComparison.OrdinalIgnoreCase)
                    ? SmartStatus.Ok
                    : SmartStatus.Unknown,
            });
        }

        return devices;
    }

    private static string MapBusType(int busType) => busType switch
    {
        1 => "SCSI",
        3 => "ATA",
        7 => "USB",
        8 => "RAID",
        9 => "iSCSI",
        10 => "SAS",
        11 => "SATA",
        12 => "SD",
        13 => "MMC",
        17 => "NVMe",
        _ => "Unknown",
    };

    private static StorageMediaType MapMediaType(int mediaType) => mediaType switch
    {
        3 => StorageMediaType.Hdd,
        4 => StorageMediaType.Ssd,
        _ => StorageMediaType.Unknown,
    };

    private static SmartStatus MapHealth(int health) => health switch
    {
        0 => SmartStatus.Ok,
        1 => SmartStatus.Warning,
        2 => SmartStatus.Failing,
        _ => SmartStatus.Unknown,
    };
}
