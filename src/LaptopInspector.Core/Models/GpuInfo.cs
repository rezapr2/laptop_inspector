namespace LaptopInspector.Core.Models;

/// <summary>Graphics adapter description.</summary>
public sealed class GpuInfo
{
    public string Name { get; init; } = "Unknown";
    public string DriverVersion { get; init; } = "Unknown";
    public DateTimeOffset? DriverDate { get; init; }

    /// <summary>Dedicated video memory in bytes (0 when shared/unknown).</summary>
    public long AdapterRamBytes { get; init; }

    public string VideoProcessor { get; init; } = "Unknown";
    public string CurrentResolution { get; init; } = "Unknown";
    public int? RefreshRateHz { get; init; }
}
