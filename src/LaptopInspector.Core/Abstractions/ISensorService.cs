using LaptopInspector.Core.Models;

namespace LaptopInspector.Core.Abstractions;

/// <summary>
/// Live hardware-sensor provider (temperatures, clocks, loads, fans, voltages,
/// power) backed by LibreHardwareMonitor. Implementations open privileged
/// hardware handles and therefore must be disposed.
/// </summary>
public interface ISensorService : IDisposable
{
    /// <summary>Opens the underlying hardware monitor. Requires administrator rights.</summary>
    void Open();

    /// <summary>Re-reads every sensor and returns the current snapshot.</summary>
    IReadOnlyList<SensorReading> ReadAll();

    /// <summary>Convenience helper returning only temperature sensors.</summary>
    IReadOnlyList<SensorReading> ReadTemperatures();
}
