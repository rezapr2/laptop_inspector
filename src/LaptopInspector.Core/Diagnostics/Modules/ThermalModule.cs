using LaptopInspector.Core.Models;
using Microsoft.Extensions.Logging;

namespace LaptopInspector.Core.Diagnostics.Modules;

/// <summary>Samples CPU/GPU temperatures at idle and flags overheating.</summary>
public sealed class ThermalModule : DiagnosticModuleBase
{
    public ThermalModule(ILogger<ThermalModule> logger) : base(logger) { }

    public override string Id => "sensors.thermal";
    public override string Title => "Thermals";
    public override string Description => "Reads CPU/GPU/SSD temperatures from hardware sensors.";
    public override string Category => "Sensors";
    public override int Order => 10;
    public override bool RequiresAdministrator => true;

    protected override Task<DiagnosticResult> ExecuteAsync(
        DiagnosticContext context, IProgress<double>? progress, CancellationToken cancellationToken)
    {
        var temps = context.Sensors.ReadTemperatures();
        context.Publish("temperatures", temps);

        if (temps.Count == 0)
        {
            return Task.FromResult(Result(DiagnosticStatus.Warning,
                "No temperature sensors available (elevation may be required)."));
        }

        var cpuMax = temps
            .Where(t => t.HardwareName.Contains("CPU", StringComparison.OrdinalIgnoreCase))
            .Select(t => t.Value)
            .DefaultIfEmpty(0)
            .Max();

        var status = cpuMax switch
        {
            0 => DiagnosticStatus.Warning,
            < 75 => DiagnosticStatus.Passed,
            < 90 => DiagnosticStatus.Warning,
            _ => DiagnosticStatus.Failed,
        };

        var details = temps
            .GroupBy(t => t.HardwareName)
            .ToDictionary(g => g.Key, g => string.Join(", ", g.Select(s => $"{s.SensorName}: {s.Value:0.#} °C")));

        return Task.FromResult(Result(status, $"Peak CPU temperature: {cpuMax:0.#} °C (idle).", details));
    }
}
