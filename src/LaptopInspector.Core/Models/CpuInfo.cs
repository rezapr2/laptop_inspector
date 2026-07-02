namespace LaptopInspector.Core.Models;

/// <summary>Processor identity and topology.</summary>
public sealed class CpuInfo
{
    public string Name { get; init; } = "Unknown";
    public string Manufacturer { get; init; } = "Unknown";

    /// <summary>Detected micro-architecture generation, e.g. "Intel 12th Gen".</summary>
    public string Generation { get; init; } = "Unknown";

    public int CoreCount { get; init; }
    public int ThreadCount { get; init; }

    /// <summary>Advertised base frequency in MHz.</summary>
    public int BaseClockMhz { get; init; }

    /// <summary>Maximum boost frequency in MHz (if reported by firmware).</summary>
    public int MaxClockMhz { get; init; }

    public string Socket { get; init; } = "Unknown";
    public int L2CacheKb { get; init; }
    public int L3CacheKb { get; init; }
}
