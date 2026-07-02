using System.Collections.ObjectModel;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LaptopInspector.App.Infrastructure;
using LaptopInspector.Core.Abstractions;
using LaptopInspector.Core.Diagnostics;
using LaptopInspector.Core.Models;

namespace LaptopInspector.App.ViewModels;

/// <summary>Processor details, a live load sparkline and the stress benchmark.</summary>
public sealed partial class CpuViewModel : ViewModelBase
{
    private const int MaxSamples = 60;

    private readonly ISystemInfoService _systemInfo;
    private readonly ISensorService _sensors;
    private readonly IDiagnosticModuleRegistry _registry;
    private readonly DiagnosticContext _context;
    private readonly IInspectionSession _session;
    private readonly DispatcherTimer _timer;

    [ObservableProperty] private CpuInfo _cpu = new();
    [ObservableProperty] private double _currentLoad;
    [ObservableProperty] private double _currentClockMhz;
    [ObservableProperty] private double _packageTemperature;
    [ObservableProperty] private bool _isStressRunning;
    [ObservableProperty] private double _stressProgress;
    [ObservableProperty] private string? _stressSummary;

    public CpuViewModel(
        ISystemInfoService systemInfo,
        ISensorService sensors,
        IDiagnosticModuleRegistry registry,
        DiagnosticContext context,
        IInspectionSession session)
    {
        _systemInfo = systemInfo;
        _sensors = sensors;
        _registry = registry;
        _context = context;
        _session = session;

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += (_, _) => SampleSensors();
    }

    public override string Title => "Processor";
    public override string Glyph => "";

    /// <summary>Rolling window of recent load percentages for the sparkline.</summary>
    public ObservableCollection<double> LoadHistory { get; } = new();

    protected override async Task LoadAsync()
    {
        var system = await _systemInfo.GetSystemInfoAsync().ConfigureAwait(true);
        Cpu = system.Cpu;
        _timer.Start();
    }

    private void SampleSensors()
    {
        var readings = _sensors.ReadAll();

        CurrentLoad = readings
            .Where(r => r.Kind == SensorKind.Load
                && r.HardwareName.Contains("CPU", StringComparison.OrdinalIgnoreCase)
                && r.SensorName.Contains("Total", StringComparison.OrdinalIgnoreCase))
            .Select(r => r.Value)
            .DefaultIfEmpty(CurrentLoad)
            .First();

        CurrentClockMhz = readings
            .Where(r => r.Kind == SensorKind.Clock
                && r.HardwareName.Contains("CPU", StringComparison.OrdinalIgnoreCase)
                && r.SensorName.Contains("Core", StringComparison.OrdinalIgnoreCase))
            .Select(r => r.Value)
            .DefaultIfEmpty(CurrentClockMhz)
            .Max();

        PackageTemperature = readings
            .Where(r => r.Kind == SensorKind.Temperature
                && r.HardwareName.Contains("CPU", StringComparison.OrdinalIgnoreCase))
            .Select(r => r.Value)
            .DefaultIfEmpty(PackageTemperature)
            .Max();

        LoadHistory.Add(CurrentLoad);
        while (LoadHistory.Count > MaxSamples)
        {
            LoadHistory.RemoveAt(0);
        }
    }

    [RelayCommand]
    private async Task RunStressAsync()
    {
        if (_registry.Find("cpu.stress") is not { } module)
        {
            return;
        }

        IsStressRunning = true;
        StressSummary = "Running all-core stress test…";
        var progress = new Progress<double>(p => StressProgress = p * 100);
        try
        {
            var result = await module.RunAsync(_context, progress).ConfigureAwait(true);
            _session.RecordResult(result);
            StressSummary = result.Summary;
        }
        finally
        {
            IsStressRunning = false;
            StressProgress = 0;
        }
    }
}
