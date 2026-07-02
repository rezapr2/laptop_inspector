using LaptopInspector.Core.Abstractions;
using LaptopInspector.Core.Diagnostics;
using LaptopInspector.Core.Diagnostics.Modules;
using LaptopInspector.Core.Services;
using LaptopInspector.Core.Services.Export;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace LaptopInspector.Core.DependencyInjection;

/// <summary>
/// Registers every Core service, exporter and diagnostic module. The App layer
/// calls this once; adding a new module here (or via a plugin) is the only
/// change required to surface a new diagnostic (Open/Closed Principle).
/// </summary>
public static class CoreServiceCollectionExtensions
{
    public static IServiceCollection AddLaptopInspectorCore(this IServiceCollection services)
    {
        // Hardware / information services.
        services.TryAddSingleton<ISystemInfoService, WmiSystemInfoService>();
        services.TryAddSingleton<IBatteryService, BatteryService>();
        services.TryAddSingleton<IStorageService, WmiStorageService>();
        services.TryAddSingleton<ISensorService, LibreHardwareSensorService>();
        services.TryAddSingleton<INetworkService, NetworkService>();
        services.TryAddSingleton<IDeviceHealthService, DeviceHealthService>();
        services.TryAddSingleton<IHealthScoreService, HealthScoreService>();

        // Diagnostic engine. The context is built via a factory so it can capture
        // the process elevation state (some modules need administrator rights).
        services.TryAddSingleton(sp => new DiagnosticContext(
            sp.GetRequiredService<ISystemInfoService>(),
            sp.GetRequiredService<IBatteryService>(),
            sp.GetRequiredService<IStorageService>(),
            sp.GetRequiredService<ISensorService>(),
            sp.GetRequiredService<INetworkService>(),
            sp.GetRequiredService<IDeviceHealthService>())
        {
            IsElevated = ElevationHelper.IsProcessElevated(),
        });
        services.TryAddSingleton<IDiagnosticModuleRegistry, DiagnosticModuleRegistry>();

        // Built-in diagnostic modules (discovered via IEnumerable<IDiagnosticModule>).
        services.AddDiagnosticModule<BatteryWearModule>();
        services.AddDiagnosticModule<SmartHealthModule>();
        services.AddDiagnosticModule<ThermalModule>();
        services.AddDiagnosticModule<DeviceManagerModule>();
        services.AddDiagnosticModule<CpuStressModule>();

        // Report exporters (selected by ReportFormat at runtime).
        services.AddSingleton<IReportExporter, PdfReportExporter>();
        services.AddSingleton<IReportExporter, JsonReportExporter>();
        services.AddSingleton<IReportExporter, CsvReportExporter>();

        return services;
    }

    /// <summary>Registers a diagnostic module both as itself and in the module set.</summary>
    public static IServiceCollection AddDiagnosticModule<TModule>(this IServiceCollection services)
        where TModule : class, IDiagnosticModule
    {
        services.AddSingleton<TModule>();
        services.AddSingleton<IDiagnosticModule>(sp => sp.GetRequiredService<TModule>());
        return services;
    }
}
