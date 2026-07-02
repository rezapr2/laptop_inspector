using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LaptopInspector.Core.Abstractions;
using LaptopInspector.Core.Models;

namespace LaptopInspector.App.ViewModels;

/// <summary>Live view of every hardware sensor, grouped by device and refreshed on a timer.</summary>
public sealed partial class SensorsViewModel : ViewModelBase
{
    private readonly ISensorService _sensors;
    private readonly DispatcherTimer _timer;

    [ObservableProperty] private bool _isMonitoring;

    public SensorsViewModel(ISensorService sensors)
    {
        _sensors = sensors;

        Readings = new ObservableCollection<SensorReading>();
        GroupedView = CollectionViewSource.GetDefaultView(Readings);
        GroupedView.GroupDescriptions.Add(new PropertyGroupDescription(nameof(SensorReading.HardwareName)));

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        _timer.Tick += (_, _) => Refresh();
    }

    public override string Title => "Sensors";
    public override string Glyph => "";

    public ObservableCollection<SensorReading> Readings { get; }

    /// <summary>Grouped, live-updating projection bound by the view.</summary>
    public ICollectionView GroupedView { get; }

    protected override Task LoadAsync()
    {
        Refresh();
        StartMonitoring();
        return Task.CompletedTask;
    }

    [RelayCommand]
    private void ToggleMonitoring()
    {
        if (IsMonitoring)
        {
            _timer.Stop();
            IsMonitoring = false;
        }
        else
        {
            StartMonitoring();
        }
    }

    private void StartMonitoring()
    {
        _timer.Start();
        IsMonitoring = true;
    }

    private void Refresh()
    {
        var latest = _sensors.ReadAll();
        if (latest.Count == 0)
        {
            StatusMessage = "No sensors available. Run as administrator for full sensor access.";
            return;
        }

        // Reconcile in place so grouping/sort stays stable across ticks.
        var byKey = latest.ToDictionary(r => (r.HardwareName, r.SensorName));
        for (var i = Readings.Count - 1; i >= 0; i--)
        {
            if (!byKey.ContainsKey((Readings[i].HardwareName, Readings[i].SensorName)))
            {
                Readings.RemoveAt(i);
            }
        }

        var existing = Readings.ToDictionary(r => (r.HardwareName, r.SensorName));
        foreach (var reading in latest)
        {
            var key = (reading.HardwareName, reading.SensorName);
            if (existing.TryGetValue(key, out var current))
            {
                var index = Readings.IndexOf(current);
                Readings[index] = reading; // Replace to raise change notification.
            }
            else
            {
                Readings.Add(reading);
            }
        }

        StatusMessage = $"{Readings.Count} sensors • updated {DateTime.Now:T}";
    }
}
