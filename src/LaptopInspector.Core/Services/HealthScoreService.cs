using LaptopInspector.Core.Abstractions;
using LaptopInspector.Core.Models;

namespace LaptopInspector.Core.Services;

/// <summary>
/// Deterministic, weighted health-scoring engine. Each signal is normalised to
/// 0–100, weighted, and averaged. Missing signals are dropped and the remaining
/// weights renormalised, so a desktop with no battery still scores fairly.
/// Pure and side-effect free → fully unit-testable.
/// </summary>
public sealed class HealthScoreService : IHealthScoreService
{
    // Relative weights per contributor. Only present contributors are counted.
    private const double BatteryWeight = 0.25;
    private const double StorageWeight = 0.25;
    private const double ThermalWeight = 0.15;
    private const double DeviceWeight = 0.10;
    private const double ChecklistWeight = 0.15;
    private const double MemoryWeight = 0.05;
    private const double ActivationWeight = 0.05;

    public HealthScore Calculate(
        BatteryInfo? battery,
        IReadOnlyList<StorageDevice>? storage,
        IReadOnlyList<SensorReading>? sensors,
        MemoryInfo? memory,
        WindowsInfo? windows,
        IReadOnlyList<DeviceHealthEntry>? devices,
        IReadOnlyList<ChecklistItem>? checklist)
    {
        var components = new List<HealthComponent>();

        if (battery is { IsPresent: true })
        {
            components.Add(ScoreBattery(battery));
        }

        if (storage is { Count: > 0 })
        {
            components.Add(ScoreStorage(storage));
        }

        if (ScoreThermal(sensors) is { } thermal)
        {
            components.Add(thermal);
        }

        if (memory is { TotalBytes: > 0 })
        {
            components.Add(new HealthComponent
            {
                Name = "Memory",
                Weight = MemoryWeight,
                Score = 100,
                Detail = $"{Bytes(memory.TotalBytes)} installed across {memory.SlotsUsed} slot(s)",
            });
        }

        if (windows is not null)
        {
            components.Add(ScoreActivation(windows));
        }

        if (devices is not null)
        {
            components.Add(ScoreDevices(devices));
        }

        if (ScoreChecklist(checklist) is { } manual)
        {
            components.Add(manual);
        }

        var totalWeight = components.Sum(c => c.Weight);
        var overall = totalWeight > 0
            ? Math.Round(components.Sum(c => c.Score * c.Weight) / totalWeight, 1)
            : 0;

        return new HealthScore
        {
            Overall = overall,
            Rating = HealthScore.ToRating(overall),
            Components = components,
        };
    }

    private static HealthComponent ScoreBattery(BatteryInfo b)
    {
        var score = Clamp(b.HealthPercent);
        // Extra penalty for heavy cycling beyond a typical 800-cycle design life.
        if (b.CycleCount > 800)
        {
            score = Clamp(score - Math.Min(20, (b.CycleCount - 800) / 40.0));
        }

        return new HealthComponent
        {
            Name = "Battery",
            Weight = BatteryWeight,
            Score = score,
            Detail = $"{b.HealthPercent:0.#}% health, {b.CycleCount} cycles, {b.WearLevelPercent:0.#}% wear",
        };
    }

    private static HealthComponent ScoreStorage(IReadOnlyList<StorageDevice> drives)
    {
        // Weakest drive drives the score (a single failing disk condemns the machine).
        double worst = 100;
        foreach (var d in drives)
        {
            var smartBase = d.SmartStatus switch
            {
                SmartStatus.Ok => 100.0,
                SmartStatus.Warning => 50.0,
                SmartStatus.Failing => 10.0,
                _ => 80.0,
            };
            var wearScore = d.HealthPercent ?? (d.MediaType == StorageMediaType.Ssd ? 90.0 : 95.0);
            worst = Math.Min(worst, Math.Min(smartBase, wearScore));
        }

        var lead = drives[0];
        return new HealthComponent
        {
            Name = "Storage / SMART",
            Weight = StorageWeight,
            Score = Clamp(worst),
            Detail = $"{drives.Count} drive(s); worst SMART {lead.SmartStatus}",
        };
    }

    private static HealthComponent? ScoreThermal(IReadOnlyList<SensorReading>? sensors)
    {
        if (sensors is null)
        {
            return null;
        }

        var cpuTemps = sensors
            .Where(s => s.Kind == SensorKind.Temperature
                && s.HardwareName.Contains("CPU", StringComparison.OrdinalIgnoreCase))
            .Select(s => s.Value)
            .ToList();

        if (cpuTemps.Count == 0)
        {
            return null;
        }

        var max = cpuTemps.Max();
        // 55 °C or below is ideal; every degree above costs ~1.5 points.
        var score = Clamp(100 - Math.Max(0, max - 55) * 1.5);
        return new HealthComponent
        {
            Name = "CPU Thermals",
            Weight = ThermalWeight,
            Score = score,
            Detail = $"Peak CPU temperature {max:0.#} °C",
        };
    }

    private static HealthComponent ScoreActivation(WindowsInfo windows)
    {
        var score = windows.Activation switch
        {
            ActivationStatus.Licensed => 100.0,
            ActivationStatus.OutOfBox => 80.0,
            ActivationStatus.Notification => 60.0,
            ActivationStatus.OutOfTolerance => 50.0,
            ActivationStatus.Unlicensed => 0.0,
            _ => 70.0,
        };

        return new HealthComponent
        {
            Name = "Windows Activation",
            Weight = ActivationWeight,
            Score = score,
            Detail = windows.Activation.ToString(),
        };
    }

    private static HealthComponent ScoreDevices(IReadOnlyList<DeviceHealthEntry> devices)
    {
        var problems = devices.Count(d => d.HasProblem);
        var score = Clamp(100 - problems * 10.0);
        return new HealthComponent
        {
            Name = "Drivers / Devices",
            Weight = DeviceWeight,
            Score = score,
            Detail = problems == 0 ? "No problem devices" : $"{problems} device(s) with issues",
        };
    }

    private static HealthComponent? ScoreChecklist(IReadOnlyList<ChecklistItem>? checklist)
    {
        var rated = checklist?.Where(i => i.Rating != ChecklistRating.NotChecked).ToList();
        if (rated is not { Count: > 0 })
        {
            return null;
        }

        double weighted = 0, weight = 0;
        foreach (var item in rated)
        {
            var value = item.Rating switch
            {
                ChecklistRating.Good => 100.0,
                ChecklistRating.Acceptable => 60.0,
                ChecklistRating.Poor => 20.0,
                _ => 0.0,
            };
            weighted += value * item.Weight;
            weight += item.Weight;
        }

        return new HealthComponent
        {
            Name = "Manual Checklist",
            Weight = ChecklistWeight,
            Score = Clamp(weight > 0 ? weighted / weight : 0),
            Detail = $"{rated.Count} item(s) inspected",
        };
    }

    private static double Clamp(double value) => Math.Clamp(Math.Round(value, 1), 0, 100);

    private static string Bytes(long bytes)
    {
        double gb = bytes / (1024.0 * 1024 * 1024);
        return gb >= 1 ? $"{gb:0.#} GB" : $"{bytes / (1024.0 * 1024):0} MB";
    }
}
