using LaptopInspector.Core.Models;

namespace LaptopInspector.Core.Abstractions;

/// <summary>Combines the individual diagnostic signals into one weighted score.</summary>
public interface IHealthScoreService
{
    /// <summary>
    /// Computes the overall condition score from the collected inspection data.
    /// Any argument may be <c>null</c>/empty; the corresponding component is then
    /// omitted and the remaining weights are renormalised.
    /// </summary>
    HealthScore Calculate(
        BatteryInfo? battery,
        IReadOnlyList<StorageDevice>? storage,
        IReadOnlyList<SensorReading>? sensors,
        MemoryInfo? memory,
        WindowsInfo? windows,
        IReadOnlyList<DeviceHealthEntry>? devices,
        IReadOnlyList<ChecklistItem>? checklist);
}
