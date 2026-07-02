namespace LaptopInspector.Core.Models;

/// <summary>Category of a hardware sensor value.</summary>
public enum SensorKind
{
    Unknown = 0,
    Temperature,
    Load,
    Clock,
    Fan,
    Voltage,
    Power,
    Data,
    Throughput,
}

/// <summary>A single named sensor sample from LibreHardwareMonitor.</summary>
public sealed class SensorReading
{
    public required string HardwareName { get; init; }
    public required string SensorName { get; init; }
    public SensorKind Kind { get; init; } = SensorKind.Unknown;
    public double Value { get; init; }
    public string Unit { get; init; } = string.Empty;
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.Now;
}
