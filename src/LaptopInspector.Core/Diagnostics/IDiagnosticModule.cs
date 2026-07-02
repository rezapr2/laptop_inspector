using LaptopInspector.Core.Models;

namespace LaptopInspector.Core.Diagnostics;

/// <summary>
/// A self-contained, automatable diagnostic unit (CPU stress, SMART check,
/// battery wear, ...). New capabilities are added by implementing this
/// interface — existing modules never need to change (Open/Closed Principle).
///
/// Modules are discovered automatically both from the DI container and from
/// external assemblies dropped into the <c>Plugins</c> folder, satisfying the
/// "add new modules as independent plugins" requirement.
/// </summary>
public interface IDiagnosticModule
{
    /// <summary>Stable, unique identifier (used in reports and persistence).</summary>
    string Id { get; }

    /// <summary>Human-readable name shown in the UI.</summary>
    string Title { get; }

    string Description { get; }

    /// <summary>Logical grouping, e.g. "Hardware", "Storage", "Connectivity".</summary>
    string Category { get; }

    /// <summary>Sort order within its category.</summary>
    int Order { get; }

    /// <summary>True when the module needs elevation to produce full results.</summary>
    bool RequiresAdministrator { get; }

    /// <summary>Executes the diagnostic and returns a normalised result.</summary>
    Task<DiagnosticResult> RunAsync(
        DiagnosticContext context,
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default);
}
