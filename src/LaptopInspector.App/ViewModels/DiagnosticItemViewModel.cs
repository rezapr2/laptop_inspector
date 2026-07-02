using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LaptopInspector.App.Infrastructure;
using LaptopInspector.Core.Diagnostics;
using LaptopInspector.Core.Models;

namespace LaptopInspector.App.ViewModels;

/// <summary>Wraps a single <see cref="IDiagnosticModule"/> with runnable UI state.</summary>
public sealed partial class DiagnosticItemViewModel : ObservableObject
{
    private readonly IDiagnosticModule _module;
    private readonly DiagnosticContext _context;
    private readonly IInspectionSession _session;

    [ObservableProperty] private DiagnosticStatus _status = DiagnosticStatus.NotRun;
    [ObservableProperty] private string _summary = "Not run yet.";
    [ObservableProperty] private double _progress;
    [ObservableProperty] private bool _isRunning;

    public DiagnosticItemViewModel(
        IDiagnosticModule module, DiagnosticContext context, IInspectionSession session)
    {
        _module = module;
        _context = context;
        _session = session;
    }

    public string Id => _module.Id;
    public string Title => _module.Title;
    public string Description => _module.Description;
    public string Category => _module.Category;
    public bool RequiresAdministrator => _module.RequiresAdministrator;

    /// <summary>Latest result, exposed for the parent to aggregate on "Run all".</summary>
    public DiagnosticResult? LastResult { get; private set; }

    [RelayCommand]
    public async Task RunAsync()
    {
        IsRunning = true;
        Status = DiagnosticStatus.Running;
        Summary = "Running…";
        var progress = new Progress<double>(p => Progress = p * 100);
        try
        {
            var result = await _module.RunAsync(_context, progress).ConfigureAwait(true);
            LastResult = result;
            Status = result.Status;
            Summary = result.Summary;
            _session.RecordResult(result);
        }
        finally
        {
            IsRunning = false;
            Progress = 0;
        }
    }
}
