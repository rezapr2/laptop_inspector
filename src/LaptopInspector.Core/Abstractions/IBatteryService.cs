using LaptopInspector.Core.Models;

namespace LaptopInspector.Core.Abstractions;

/// <summary>Reads battery pack condition and generates the Windows battery report.</summary>
public interface IBatteryService
{
    Task<BatteryInfo> GetBatteryInfoAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Runs <c>powercfg /batteryreport</c> and returns the path to the generated
    /// HTML report, or <c>null</c> if generation failed / no battery is present.
    /// </summary>
    Task<string?> GenerateBatteryReportAsync(
        string outputDirectory,
        CancellationToken cancellationToken = default);
}
