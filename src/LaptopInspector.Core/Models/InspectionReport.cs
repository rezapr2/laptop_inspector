namespace LaptopInspector.Core.Models;

/// <summary>
/// Full, serialisable snapshot of an inspection session. This is the object
/// the export services (PDF / JSON / CSV) consume.
/// </summary>
public sealed class InspectionReport
{
    public DateTimeOffset GeneratedAt { get; init; } = DateTimeOffset.Now;
    public string InspectorName { get; init; } = string.Empty;
    public string? PhotoPath { get; init; }

    public SystemInfo System { get; init; } = new();
    public BatteryInfo Battery { get; init; } = new();
    public IReadOnlyList<StorageDevice> Storage { get; init; } = Array.Empty<StorageDevice>();
    public IReadOnlyList<NetworkAdapterInfo> Network { get; init; } = Array.Empty<NetworkAdapterInfo>();
    public IReadOnlyList<DeviceHealthEntry> DeviceIssues { get; init; } = Array.Empty<DeviceHealthEntry>();
    public IReadOnlyList<SensorReading> Sensors { get; init; } = Array.Empty<SensorReading>();
    public IReadOnlyList<DiagnosticResult> Diagnostics { get; init; } = Array.Empty<DiagnosticResult>();
    public IReadOnlyList<ChecklistItem> Checklist { get; init; } = Array.Empty<ChecklistItem>();
    public HealthScore Health { get; init; } = new();

    /// <summary>Diagnostics that finished in a Failed or Warning state.</summary>
    public IEnumerable<DiagnosticResult> FailedDiagnostics =>
        Diagnostics.Where(d => d.Status is DiagnosticStatus.Failed or DiagnosticStatus.Warning);
}
