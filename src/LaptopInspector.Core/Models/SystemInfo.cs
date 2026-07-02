namespace LaptopInspector.Core.Models;

/// <summary>
/// Top-level identity and specification snapshot of the inspected machine.
/// Aggregates the sub-reports produced by the various hardware services.
/// </summary>
public sealed class SystemInfo
{
    public string Manufacturer { get; init; } = "Unknown";
    public string Model { get; init; } = "Unknown";
    public string SerialNumber { get; init; } = "Unknown";
    public string SystemType { get; init; } = "Unknown";

    public BiosInfo Bios { get; init; } = new();
    public WindowsInfo Windows { get; init; } = new();
    public CpuInfo Cpu { get; init; } = new();
    public IReadOnlyList<GpuInfo> Gpus { get; init; } = Array.Empty<GpuInfo>();
    public MemoryInfo Memory { get; init; } = new();

    /// <summary>Moment the snapshot was captured (local time).</summary>
    public DateTimeOffset CapturedAt { get; init; } = DateTimeOffset.Now;
}
