using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LaptopInspector.App.Infrastructure;
using LaptopInspector.Core.Abstractions;
using LaptopInspector.Core.Models;
using Microsoft.Extensions.Logging;

namespace LaptopInspector.App.ViewModels;

/// <summary>Builds the consolidated report and exports it as PDF, JSON or CSV.</summary>
public sealed partial class ReportViewModel : ViewModelBase
{
    private readonly IReportBuilder _builder;
    private readonly IReadOnlyList<IReportExporter> _exporters;
    private readonly IDialogService _dialogs;
    private readonly IInspectionSession _session;
    private readonly ILogger<ReportViewModel> _logger;

    [ObservableProperty] private InspectionReport? _report;
    [ObservableProperty] private bool _isBuilding;

    public ReportViewModel(
        IReportBuilder builder,
        IEnumerable<IReportExporter> exporters,
        IDialogService dialogs,
        IInspectionSession session,
        ILogger<ReportViewModel> logger)
    {
        _builder = builder;
        _exporters = exporters.ToList();
        _dialogs = dialogs;
        _session = session;
        _logger = logger;
    }

    public override string Title => "Inspection Report";
    public override string Glyph => "";

    public string InspectorName
    {
        get => _session.InspectorName;
        set
        {
            if (_session.InspectorName == value)
            {
                return;
            }

            _session.InspectorName = value;
            OnPropertyChanged();
        }
    }

    public string PhotoPath => _session.PhotoPath ?? "No photo selected";

    protected override async Task LoadAsync() => await BuildAsync().ConfigureAwait(true);

    [RelayCommand]
    private async Task BuildAsync()
    {
        IsBuilding = true;
        StatusMessage = "Compiling report…";
        try
        {
            Report = await _builder.BuildAsync().ConfigureAwait(true);
            StatusMessage = $"Report ready • overall score {Report.Health.Overall:0}/100";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Report build failed.");
            _dialogs.ShowError($"Could not build the report: {ex.Message}");
        }
        finally
        {
            IsBuilding = false;
        }
    }

    [RelayCommand]
    private void PickPhoto()
    {
        var path = _dialogs.OpenFile("Select a laptop photo",
            "Images|*.png;*.jpg;*.jpeg;*.bmp|All files|*.*");
        if (path is not null)
        {
            _session.PhotoPath = path;
            OnPropertyChanged(nameof(PhotoPath));
        }
    }

    [RelayCommand]
    private Task ExportPdfAsync() => ExportAsync(ReportFormat.Pdf, "PDF|*.pdf");

    [RelayCommand]
    private Task ExportJsonAsync() => ExportAsync(ReportFormat.Json, "JSON|*.json");

    [RelayCommand]
    private Task ExportCsvAsync() => ExportAsync(ReportFormat.Csv, "CSV|*.csv");

    private async Task ExportAsync(ReportFormat format, string filter)
    {
        var exporter = _exporters.FirstOrDefault(e => e.Format == format);
        if (exporter is null)
        {
            return;
        }

        if (Report is null)
        {
            await BuildAsync().ConfigureAwait(true);
        }

        if (Report is null)
        {
            return;
        }

        var suggested = $"LaptopInspection-{Report.System.Model}-{DateTime.Now:yyyyMMdd}"
            .Replace(' ', '_');
        var path = _dialogs.SaveFile($"Export report as {format}", suggested + exporter.FileExtension, filter);
        if (path is null)
        {
            return;
        }

        try
        {
            await exporter.ExportAsync(Report, path).ConfigureAwait(true);
            StatusMessage = $"Exported to {path}";
            if (_dialogs.Confirm($"Report exported to:\n{path}\n\nOpen it now?"))
            {
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Export ({Format}) failed.", format);
            _dialogs.ShowError($"Export failed: {ex.Message}");
        }
    }
}
