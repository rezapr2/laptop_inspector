namespace LaptopInspector.Core.Diagnostics;

/// <summary>
/// Central catalogue of all available diagnostic modules — those registered in
/// DI plus any discovered from external plugin assemblies.
/// </summary>
public interface IDiagnosticModuleRegistry
{
    /// <summary>All known modules, ordered by category then <see cref="IDiagnosticModule.Order"/>.</summary>
    IReadOnlyList<IDiagnosticModule> Modules { get; }

    IDiagnosticModule? Find(string id);

    /// <summary>Scans <paramref name="pluginDirectory"/> for extra module assemblies.</summary>
    void LoadPlugins(string pluginDirectory);
}
