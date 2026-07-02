using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LaptopInspector.App.Infrastructure;
using LaptopInspector.Core.Abstractions;
using LaptopInspector.Core.Models;
using LaptopInspector.Core.Services.Formatting;
using Microsoft.Extensions.Logging;

namespace LaptopInspector.App.ViewModels;

/// <summary>Landing page: at-a-glance specs plus the overall health score.</summary>
public sealed partial class DashboardViewModel : ViewModelBase
{
    private readonly ISystemInfoService _systemInfo;
    private readonly IBatteryService _battery;
    private readonly IStorageService _storage;
    private readonly ISensorService _sensors;
    private readonly IDeviceHealthService _deviceHealth;
    private readonly IHealthScoreService _healthScore;
    private readonly IInspectionSession _session;
    private readonly ILogger<DashboardViewModel> _logger;

    [ObservableProperty]
    private double _overallScore;

    [ObservableProperty]
    private string _rating = "—";

    [ObservableProperty]
    private string _machineName = "Scanning…";

    public DashboardViewModel(
        ISystemInfoService systemInfo,
        IBatteryService battery,
        IStorageService storage,
        ISensorService sensors,
        IDeviceHealthService deviceHealth,
        IHealthScoreService healthScore,
        IInspectionSession session,
        ILogger<DashboardViewModel> logger)
    {
        _systemInfo = systemInfo;
        _battery = battery;
        _storage = storage;
        _sensors = sensors;
        _deviceHealth = deviceHealth;
        _healthScore = healthScore;
        _session = session;
        _logger = logger;
    }

    public override string Title => "Dashboard";
    public override string Glyph => "";

    public ObservableCollection<MetricCard> Cards { get; } = new();
    public ObservableCollection<HealthComponent> HealthComponents { get; } = new();

    [RelayCommand]
    private async Task RefreshAsync()
    {
        InvalidateActivation();
        await OnActivatedAsync().ConfigureAwait(true);
    }

    protected override async Task LoadAsync()
    {
        IsBusy = true;
        StatusMessage = "Collecting hardware information…";
        try
        {
            var system = await _systemInfo.GetSystemInfoAsync().ConfigureAwait(true);
            var battery = await _battery.GetBatteryInfoAsync().ConfigureAwait(true);
            var drives = await _storage.GetStorageDevicesAsync().ConfigureAwait(true);
            var devices = await _deviceHealth.GetDevicesAsync().ConfigureAwait(true);
            var sensors = _sensors.ReadAll();

            MachineName = $"{system.Manufacturer} {system.Model}";
            BuildCards(system, battery, drives);

            var health = _healthScore.Calculate(
                battery, drives, sensors, system.Memory, system.Windows, devices, _session.Checklist);

            OverallScore = health.Overall;
            Rating = HumanRating(health.Rating);

            HealthComponents.Clear();
            foreach (var c in health.Components)
            {
                HealthComponents.Add(c);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Dashboard load failed.");
            StatusMessage = "Some information could not be read (try running as administrator).";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void BuildCards(SystemInfo system, BatteryInfo battery, IReadOnlyList<StorageDevice> drives)
    {
        Cards.Clear();
        void Add(string title, string value, string glyph, string detail = "") =>
            Cards.Add(new MetricCard { Title = title, Value = value, Glyph = glyph, Detail = detail });

        Add("Serial Number", system.SerialNumber, "");
        Add("Windows", system.Windows.Edition, "", $"Build {system.Windows.Build} • {system.Windows.Activation}");
        Add("Processor", system.Cpu.Name, "", $"{system.Cpu.Generation} • {system.Cpu.CoreCount}C/{system.Cpu.ThreadCount}T");
        Add("Graphics", system.Gpus.FirstOrDefault()?.Name ?? "Unknown", "");
        Add("Memory", HumanReadable.Bytes(system.Memory.TotalBytes), "",
            $"{system.Memory.SlotsUsed}/{system.Memory.SlotsTotal} slots • {system.Memory.Modules.FirstOrDefault()?.MemoryType}");
        Add("BIOS", system.Bios.Version, "",
            $"Secure Boot {(system.Bios.SecureBootEnabled == true ? "On" : "Off")} • TPM {system.Bios.TpmVersion}");

        var primary = drives.FirstOrDefault();
        Add("Storage", primary is null ? "—" : HumanReadable.Bytes(primary.CapacityBytes), "",
            primary is null ? string.Empty : $"{primary.Interface} • SMART {primary.SmartStatus}");

        Add("Battery", battery.IsPresent ? $"{battery.HealthPercent:0.#}%" : "No battery", "",
            battery.IsPresent ? $"{battery.CycleCount} cycles • {battery.CurrentChargePercent}% now" : string.Empty);
    }

    private static string HumanRating(HealthRating rating) => rating switch
    {
        HealthRating.Excellent => "Excellent",
        HealthRating.VeryGood => "Very Good",
        HealthRating.Good => "Good",
        HealthRating.Fair => "Fair",
        _ => "Poor",
    };
}
