using LaptopInspector.Core.Models;
using Microsoft.Extensions.Logging;

namespace LaptopInspector.Core.Diagnostics.Modules;

/// <summary>Flags devices with missing drivers or error states.</summary>
public sealed class DeviceManagerModule : DiagnosticModuleBase
{
    public DeviceManagerModule(ILogger<DeviceManagerModule> logger) : base(logger) { }

    public override string Id => "system.devicemanager";
    public override string Title => "Device Manager Health";
    public override string Description => "Scans for missing drivers and problem devices.";
    public override string Category => "System";
    public override int Order => 20;

    protected override async Task<DiagnosticResult> ExecuteAsync(
        DiagnosticContext context, IProgress<double>? progress, CancellationToken cancellationToken)
    {
        var problems = await context.DeviceHealth.GetProblemDevicesAsync(cancellationToken).ConfigureAwait(false);
        context.Publish("problemDevices", problems);

        if (problems.Count == 0)
        {
            return Result(DiagnosticStatus.Passed, "All devices are working properly.");
        }

        var details = problems.ToDictionary(
            d => d.Name,
            d => $"{d.DeviceClass}: {d.ProblemDescription}");

        var status = problems.Count > 3 ? DiagnosticStatus.Failed : DiagnosticStatus.Warning;
        return Result(status, $"{problems.Count} device(s) reporting problems.", details);
    }
}
