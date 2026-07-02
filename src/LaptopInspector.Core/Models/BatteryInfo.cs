namespace LaptopInspector.Core.Models;

/// <summary>Battery pack condition derived from the embedded controller.</summary>
public sealed class BatteryInfo
{
    public bool IsPresent { get; init; }
    public string Manufacturer { get; init; } = "Unknown";
    public string Chemistry { get; init; } = "Unknown";

    /// <summary>Factory rated capacity in milliwatt-hours.</summary>
    public long DesignCapacityMwh { get; init; }

    /// <summary>Present maximum capacity (when fully charged) in milliwatt-hours.</summary>
    public long FullChargeCapacityMwh { get; init; }

    public int CycleCount { get; init; }

    /// <summary>Current charge as a percentage of full-charge capacity.</summary>
    public int CurrentChargePercent { get; init; }

    public BatteryChargingState ChargingState { get; init; } = BatteryChargingState.Unknown;
    public TimeSpan? EstimatedRuntime { get; init; }

    /// <summary>
    /// Health = FullChargeCapacity / DesignCapacity. 100 % means no measurable wear.
    /// </summary>
    public double HealthPercent =>
        DesignCapacityMwh > 0
            ? Math.Round(100.0 * FullChargeCapacityMwh / DesignCapacityMwh, 1)
            : 0;

    /// <summary>Complement of health — how much capacity has been lost.</summary>
    public double WearLevelPercent => Math.Max(0, Math.Round(100 - HealthPercent, 1));
}

public enum BatteryChargingState
{
    Unknown = 0,
    Charging,
    Discharging,
    Idle,
    OnAcNoBattery,
}
