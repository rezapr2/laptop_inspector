using LaptopInspector.Core.Models;
using Microsoft.Extensions.Logging;

namespace LaptopInspector.Core.Diagnostics.Modules;

/// <summary>Evaluates battery wear against pass/warn/fail thresholds.</summary>
public sealed class BatteryWearModule : DiagnosticModuleBase
{
    public BatteryWearModule(ILogger<BatteryWearModule> logger) : base(logger) { }

    public override string Id => "battery.wear";
    public override string Title => "Battery Wear";
    public override string Description => "Checks battery health and cycle count.";
    public override string Category => "Power";
    public override int Order => 10;

    protected override async Task<DiagnosticResult> ExecuteAsync(
        DiagnosticContext context, IProgress<double>? progress, CancellationToken cancellationToken)
    {
        var battery = await context.Battery.GetBatteryInfoAsync(cancellationToken).ConfigureAwait(false);
        context.Publish("battery", battery);

        if (!battery.IsPresent)
        {
            return Result(DiagnosticStatus.Skipped, "No battery present (desktop or removed pack).");
        }

        var status = battery.HealthPercent switch
        {
            >= 80 => DiagnosticStatus.Passed,
            >= 60 => DiagnosticStatus.Warning,
            _ => DiagnosticStatus.Failed,
        };

        var details = new Dictionary<string, string>
        {
            ["Health"] = $"{battery.HealthPercent:0.#}%",
            ["Wear Level"] = $"{battery.WearLevelPercent:0.#}%",
            ["Cycle Count"] = battery.CycleCount.ToString(),
            ["Design Capacity"] = $"{battery.DesignCapacityMwh / 1000.0:0.#} Wh",
            ["Full Charge Capacity"] = $"{battery.FullChargeCapacityMwh / 1000.0:0.#} Wh",
        };

        return Result(status, $"Battery at {battery.HealthPercent:0.#}% health ({battery.CycleCount} cycles).", details);
    }
}
