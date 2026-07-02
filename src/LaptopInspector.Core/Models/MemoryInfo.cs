namespace LaptopInspector.Core.Models;

/// <summary>Installed physical memory summary plus per-module detail.</summary>
public sealed class MemoryInfo
{
    public long TotalBytes { get; init; }
    public int SlotsTotal { get; init; }
    public int SlotsUsed { get; init; }
    public int SlotsFree => Math.Max(0, SlotsTotal - SlotsUsed);
    public IReadOnlyList<MemoryModule> Modules { get; init; } = Array.Empty<MemoryModule>();
}

/// <summary>A single installed DIMM / SODIMM.</summary>
public sealed class MemoryModule
{
    public string Manufacturer { get; init; } = "Unknown";
    public string PartNumber { get; init; } = "Unknown";
    public long CapacityBytes { get; init; }
    public int SpeedMhz { get; init; }
    public int ConfiguredSpeedMhz { get; init; }
    public string MemoryType { get; init; } = "Unknown";
    public string FormFactor { get; init; } = "Unknown";
    public string DeviceLocator { get; init; } = "Unknown";
}
