using System.Diagnostics;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LaptopInspector.App.Infrastructure;
using LaptopInspector.Core.Abstractions;
using LaptopInspector.Core.Models;
using Microsoft.Extensions.Logging;

namespace LaptopInspector.App.ViewModels;

/// <summary>Battery condition plus one-click Windows battery-report generation.</summary>
public sealed partial class BatteryViewModel : ViewModelBase
{
    private readonly IBatteryService _battery;
    private readonly IDialogService _dialogs;
    private readonly ILogger<BatteryViewModel> _logger;

    [ObservableProperty] private BatteryInfo _info = new();
    [ObservableProperty] private bool _isGeneratingReport;

    public BatteryViewModel(IBatteryService battery, IDialogService dialogs, ILogger<BatteryViewModel> logger)
    {
        _battery = battery;
        _dialogs = dialogs;
        _logger = logger;
    }

    public override string Title => "Battery";
    public override string Glyph => "";

    protected override async Task LoadAsync() =>
        Info = await _battery.GetBatteryInfoAsync().ConfigureAwait(true);

    [RelayCommand]
    private async Task RefreshAsync() =>
        Info = await _battery.GetBatteryInfoAsync().ConfigureAwait(true);

    [RelayCommand]
    private async Task GenerateReportAsync()
    {
        IsGeneratingReport = true;
        StatusMessage = "Generating battery report…";
        try
        {
            var dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "LaptopInspector", "reports");
            var path = await _battery.GenerateBatteryReportAsync(dir).ConfigureAwait(true);

            if (path is null)
            {
                _dialogs.ShowError("Could not generate the battery report. A battery may not be present.");
                return;
            }

            StatusMessage = $"Report saved to {path}";
            if (_dialogs.Confirm("Battery report generated. Open it now?"))
            {
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Battery report failed.");
            _dialogs.ShowError($"Battery report failed: {ex.Message}");
        }
        finally
        {
            IsGeneratingReport = false;
        }
    }
}
