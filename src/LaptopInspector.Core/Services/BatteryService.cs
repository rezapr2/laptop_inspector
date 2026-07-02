using System.Diagnostics;
using System.Runtime.Versioning;
using LaptopInspector.Core.Abstractions;
using LaptopInspector.Core.Models;
using LaptopInspector.Core.Services.Wmi;
using Microsoft.Extensions.Logging;

namespace LaptopInspector.Core.Services;

/// <summary>
/// Battery diagnostics using the ACPI-backed <c>root\WMI</c> battery classes
/// (design/full-charge capacity, cycle count, live charge/discharge state)
/// and <c>Win32_Battery</c> for the estimated runtime.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class BatteryService : IBatteryService
{
    private const uint UnknownRuntime = 71582788; // Win32_Battery magic "unknown" value.
    private readonly ILogger<BatteryService> _logger;

    public BatteryService(ILogger<BatteryService> logger) => _logger = logger;

    public Task<BatteryInfo> GetBatteryInfoAsync(CancellationToken cancellationToken = default)
        => Task.Run(ReadBattery, cancellationToken);

    private BatteryInfo ReadBattery()
    {
        long design = 0, fullCharge = 0;
        int cycles = 0, charge = 0;
        string manufacturer = "Unknown", chemistry = "Unknown";
        bool present = false;

        try
        {
            foreach (var s in WmiHelper.Query(
                "SELECT DesignedCapacity FROM BatteryStaticData", @"root\WMI"))
            {
                design = s.GetLong("DesignedCapacity");
                present = true;
            }

            foreach (var f in WmiHelper.Query(
                "SELECT FullChargedCapacity FROM BatteryFullChargedCapacity", @"root\WMI"))
            {
                fullCharge = f.GetLong("FullChargedCapacity");
            }

            foreach (var c in WmiHelper.Query(
                "SELECT CycleCount FROM BatteryCycleCount", @"root\WMI"))
            {
                cycles = c.GetInt("CycleCount");
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Reading root\\WMI battery classes failed.");
        }

        var state = BatteryChargingState.Unknown;
        TimeSpan? runtime = null;

        foreach (var b in WmiHelper.Query(
            "SELECT EstimatedChargeRemaining, BatteryStatus, EstimatedRunTime, " +
            "Chemistry, DeviceID FROM Win32_Battery"))
        {
            present = true;
            charge = b.GetInt("EstimatedChargeRemaining");
            manufacturer = b.GetString("DeviceID", manufacturer);
            chemistry = MapChemistry(b.GetInt("Chemistry"));
            state = MapChargingState(b.GetInt("BatteryStatus"));

            var minutes = b.GetLong("EstimatedRunTime");
            if (minutes > 0 && minutes != UnknownRuntime)
            {
                runtime = TimeSpan.FromMinutes(minutes);
            }
        }

        if (!present)
        {
            _logger.LogInformation("No battery detected (likely a desktop machine).");
            return new BatteryInfo { IsPresent = false, ChargingState = BatteryChargingState.OnAcNoBattery };
        }

        return new BatteryInfo
        {
            IsPresent = true,
            Manufacturer = manufacturer,
            Chemistry = chemistry,
            DesignCapacityMwh = design,
            FullChargeCapacityMwh = fullCharge,
            CycleCount = cycles,
            CurrentChargePercent = charge,
            ChargingState = state,
            EstimatedRuntime = runtime,
        };
    }

    public async Task<string?> GenerateBatteryReportAsync(
        string outputDirectory,
        CancellationToken cancellationToken = default)
    {
        try
        {
            Directory.CreateDirectory(outputDirectory);
            var path = Path.Combine(outputDirectory, $"battery-report-{DateTime.Now:yyyyMMdd-HHmmss}.html");

            var psi = new ProcessStartInfo
            {
                FileName = "powercfg.exe",
                Arguments = $"/batteryreport /output \"{path}\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };

            using var process = Process.Start(psi);
            if (process is null)
            {
                return null;
            }

            await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
            return process.ExitCode == 0 && File.Exists(path) ? path : null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "powercfg battery report generation failed.");
            return null;
        }
    }

    private static BatteryChargingState MapChargingState(int status) => status switch
    {
        // Win32_Battery.BatteryStatus availability codes.
        1 => BatteryChargingState.Discharging,
        2 => BatteryChargingState.OnAcNoBattery,
        3 => BatteryChargingState.Idle,       // fully charged
        6 or 7 or 8 or 9 => BatteryChargingState.Charging,
        11 => BatteryChargingState.Idle,      // partially charged, on AC
        _ => BatteryChargingState.Unknown,
    };

    private static string MapChemistry(int chemistry) => chemistry switch
    {
        1 => "Other",
        2 => "Unknown",
        3 => "Lead Acid",
        4 => "Nickel Cadmium",
        5 => "Nickel Metal Hydride",
        6 => "Lithium-ion",
        7 => "Zinc Air",
        8 => "Lithium Polymer",
        _ => "Unknown",
    };
}
