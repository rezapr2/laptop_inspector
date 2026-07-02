using System.Reflection;
using Microsoft.Extensions.Logging;

namespace LaptopInspector.Core.Diagnostics;

/// <summary>
/// Default registry. Seeded with the modules resolved from DI and able to
/// hot-load additional modules from external <c>.dll</c> plugins at runtime.
/// </summary>
public sealed class DiagnosticModuleRegistry : IDiagnosticModuleRegistry
{
    private readonly List<IDiagnosticModule> _modules;
    private readonly ILogger<DiagnosticModuleRegistry> _logger;

    public DiagnosticModuleRegistry(
        IEnumerable<IDiagnosticModule> modules,
        ILogger<DiagnosticModuleRegistry> logger)
    {
        _logger = logger;
        _modules = modules.ToList();
        Sort();
    }

    public IReadOnlyList<IDiagnosticModule> Modules => _modules;

    public IDiagnosticModule? Find(string id) =>
        _modules.FirstOrDefault(m => string.Equals(m.Id, id, StringComparison.OrdinalIgnoreCase));

    public void LoadPlugins(string pluginDirectory)
    {
        if (!Directory.Exists(pluginDirectory))
        {
            _logger.LogDebug("Plugin directory {Dir} does not exist; skipping.", pluginDirectory);
            return;
        }

        foreach (var dll in Directory.EnumerateFiles(pluginDirectory, "*.dll"))
        {
            try
            {
                var assembly = Assembly.LoadFrom(dll);
                var moduleTypes = assembly.GetTypes()
                    .Where(t => typeof(IDiagnosticModule).IsAssignableFrom(t)
                        && t is { IsAbstract: false, IsInterface: false });

                foreach (var type in moduleTypes)
                {
                    // Plugins must expose a public parameterless constructor.
                    if (Activator.CreateInstance(type) is IDiagnosticModule module
                        && Find(module.Id) is null)
                    {
                        _modules.Add(module);
                        _logger.LogInformation(
                            "Loaded plugin module {ModuleId} from {Assembly}.",
                            module.Id, assembly.GetName().Name);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to load plugin assembly {Dll}.", dll);
            }
        }

        Sort();
    }

    private void Sort() =>
        _modules.Sort((a, b) =>
        {
            var byCategory = string.CompareOrdinal(a.Category, b.Category);
            return byCategory != 0 ? byCategory : a.Order.CompareTo(b.Order);
        });
}
