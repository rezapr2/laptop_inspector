using LaptopInspector.Core.Models;
using Microsoft.Extensions.Logging;

namespace LaptopInspector.Core.Diagnostics.Modules;

/// <summary>Reports SMART overall health for every physical drive.</summary>
public sealed class SmartHealthModule : DiagnosticModuleBase
{
    public SmartHealthModule(ILogger<SmartHealthModule> logger) : base(logger) { }

    public override string Id => "storage.smart";
    public override string Title => "Storage SMART Health";
    public override string Description => "Reads SMART status, wear and power-on hours.";
    public override string Category => "Storage";
    public override int Order => 10;

    protected override async Task<DiagnosticResult> ExecuteAsync(
        DiagnosticContext context, IProgress<double>? progress, CancellationToken cancellationToken)
    {
        var drives = await context.Storage.GetStorageDevicesAsync(cancellationToken).ConfigureAwait(false);
        context.Publish("storage", drives);

        if (drives.Count == 0)
        {
            return Result(DiagnosticStatus.Warning, "No physical drives detected.");
        }

        var worst = drives.Max(d => d.SmartStatus);
        var status = worst switch
        {
            SmartStatus.Failing => DiagnosticStatus.Failed,
            SmartStatus.Warning => DiagnosticStatus.Warning,
            SmartStatus.Ok => DiagnosticStatus.Passed,
            _ => DiagnosticStatus.Warning,
        };

        var details = drives.ToDictionary(
            d => d.Model,
            d => $"{d.SmartStatus}, {(d.HealthPercent is { } h ? h + "% life, " : string.Empty)}" +
                 $"{(d.PowerOnHours is { } p ? p + " h" : "power-on n/a")}, " +
                 $"{(d.TemperatureCelsius is { } t ? t + " °C" : "temp n/a")}");

        return Result(status, $"{drives.Count} drive(s); worst SMART status: {worst}.", details);
    }
}
