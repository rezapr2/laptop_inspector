namespace LaptopInspector.Core.Models;

/// <summary>A physical storage drive plus its SMART-derived health data.</summary>
public sealed class StorageDevice
{
    public string Model { get; init; } = "Unknown";
    public string Manufacturer { get; init; } = "Unknown";
    public string SerialNumber { get; init; } = "Unknown";
    public string Firmware { get; init; } = "Unknown";

    public long CapacityBytes { get; init; }

    /// <summary>Bus type, e.g. "NVMe", "SATA", "USB".</summary>
    public string Interface { get; init; } = "Unknown";

    /// <summary>Rotational vs solid-state media.</summary>
    public StorageMediaType MediaType { get; init; } = StorageMediaType.Unknown;

    /// <summary>SMART overall assessment.</summary>
    public SmartStatus SmartStatus { get; init; } = SmartStatus.Unknown;

    public double? TemperatureCelsius { get; init; }
    public long? PowerOnHours { get; init; }
    public long? TotalBytesWritten { get; init; }

    /// <summary>Remaining life percentage (100 = new) where reported by NVMe.</summary>
    public int? HealthPercent { get; init; }
}

public enum StorageMediaType
{
    Unknown = 0,
    Hdd,
    Ssd,
}

public enum SmartStatus
{
    Unknown = 0,
    Ok,
    Warning,
    Failing,
}
