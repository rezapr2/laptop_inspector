namespace LaptopInspector.Core.Models;

/// <summary>Outcome state of an automated diagnostic module run.</summary>
public enum DiagnosticStatus
{
    NotRun = 0,
    Running,
    Passed,
    Warning,
    Failed,
    Skipped,
}

/// <summary>
/// Normalised result produced by any <see cref="Abstractions.IDiagnosticModule"/>.
/// Kept UI-agnostic so it can be serialised into reports.
/// </summary>
public sealed class DiagnosticResult
{
    public required string ModuleId { get; init; }
    public required string ModuleTitle { get; init; }
    public DiagnosticStatus Status { get; init; } = DiagnosticStatus.NotRun;
    public string Summary { get; init; } = string.Empty;

    /// <summary>Free-form key/value details rendered in the report.</summary>
    public IReadOnlyDictionary<string, string> Details { get; init; } =
        new Dictionary<string, string>();

    public DateTimeOffset CompletedAt { get; init; } = DateTimeOffset.Now;

    public static DiagnosticResult Skipped(string moduleId, string title, string reason) => new()
    {
        ModuleId = moduleId,
        ModuleTitle = title,
        Status = DiagnosticStatus.Skipped,
        Summary = reason,
    };
}
