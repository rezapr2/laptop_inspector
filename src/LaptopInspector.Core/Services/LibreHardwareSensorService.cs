using System.Runtime.Versioning;
using LaptopInspector.Core.Abstractions;
using LaptopInspector.Core.Models;
using LibreHardwareMonitor.Hardware;
using Microsoft.Extensions.Logging;

namespace LaptopInspector.Core.Services;

/// <summary>
/// Live sensor provider backed by LibreHardwareMonitor. Opening the monitor
/// loads a kernel driver, so the process should be elevated for complete data
/// (CPU package temperature, voltages, fan speeds). Reads are lazy — call
/// <see cref="ReadAll"/> on a timer from the UI to build live graphs.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class LibreHardwareSensorService : ISensorService
{
    private readonly ILogger<LibreHardwareSensorService> _logger;
    private readonly Computer _computer;
    private readonly UpdateVisitor _visitor = new();
    private bool _opened;

    public LibreHardwareSensorService(ILogger<LibreHardwareSensorService> logger)
    {
        _logger = logger;
        _computer = new Computer
        {
            IsCpuEnabled = true,
            IsGpuEnabled = true,
            IsMemoryEnabled = true,
            IsMotherboardEnabled = true,
            IsStorageEnabled = true,
            IsControllerEnabled = true,
            IsBatteryEnabled = true,
        };
    }

    public void Open()
    {
        if (_opened)
        {
            return;
        }

        try
        {
            _computer.Open();
            _opened = true;
            _logger.LogInformation("LibreHardwareMonitor opened ({Count} hardware nodes).",
                _computer.Hardware.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to open hardware monitor (administrator rights required).");
        }
    }

    public IReadOnlyList<SensorReading> ReadAll()
    {
        if (!_opened)
        {
            Open();
        }

        var readings = new List<SensorReading>();
        try
        {
            _computer.Accept(_visitor); // Refreshes every hardware + sub-hardware node.
            foreach (var hardware in _computer.Hardware)
            {
                CollectSensors(hardware, readings);
                foreach (var sub in hardware.SubHardware)
                {
                    CollectSensors(sub, readings);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Sensor read failed.");
        }

        return readings;
    }

    public IReadOnlyList<SensorReading> ReadTemperatures() =>
        ReadAll().Where(r => r.Kind == SensorKind.Temperature).ToList();

    private static void CollectSensors(IHardware hardware, List<SensorReading> readings)
    {
        foreach (var sensor in hardware.Sensors)
        {
            if (sensor.Value is not { } value || float.IsNaN(value))
            {
                continue;
            }

            var (kind, unit) = Map(sensor.SensorType);
            readings.Add(new SensorReading
            {
                HardwareName = hardware.Name,
                SensorName = sensor.Name,
                Kind = kind,
                Value = Math.Round(value, 2),
                Unit = unit,
            });
        }
    }

    private static (SensorKind Kind, string Unit) Map(SensorType type) => type switch
    {
        SensorType.Temperature => (SensorKind.Temperature, "°C"),
        SensorType.Load => (SensorKind.Load, "%"),
        SensorType.Clock => (SensorKind.Clock, "MHz"),
        SensorType.Fan => (SensorKind.Fan, "RPM"),
        SensorType.Voltage => (SensorKind.Voltage, "V"),
        SensorType.Power => (SensorKind.Power, "W"),
        SensorType.Data => (SensorKind.Data, "GB"),
        SensorType.Throughput => (SensorKind.Throughput, "MB/s"),
        _ => (SensorKind.Unknown, string.Empty),
    };

    public void Dispose()
    {
        if (_opened)
        {
            try
            {
                _computer.Close();
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Error while closing hardware monitor.");
            }
        }
    }

    /// <summary>Visitor that walks the hardware tree and refreshes each node.</summary>
    private sealed class UpdateVisitor : IVisitor
    {
        public void VisitComputer(IComputer computer) => computer.Traverse(this);

        public void VisitHardware(IHardware hardware)
        {
            hardware.Update();
            foreach (var sub in hardware.SubHardware)
            {
                sub.Accept(this);
            }
        }

        public void VisitSensor(ISensor sensor) { }

        public void VisitParameter(IParameter parameter) { }
    }
}
