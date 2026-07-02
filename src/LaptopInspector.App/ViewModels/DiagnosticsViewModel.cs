using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LaptopInspector.App.Infrastructure;
using LaptopInspector.Core.Diagnostics;
using Microsoft.Extensions.Logging;

namespace LaptopInspector.App.ViewModels;

/// <summary>
/// Lists every registered diagnostic module (including plugins) and runs them
/// individually or all at once. Also launches the Windows Memory Diagnostic.
/// </summary>
public sealed partial class DiagnosticsViewModel : ViewModelBase
{
    private readonly IDiagnosticModuleRegistry _registry;
    private readonly DiagnosticContext _context;
    private readonly IInspectionSession _session;
    private readonly ILogger<DiagnosticsViewModel> _logger;

    [ObservableProperty] private bool _isRunningAll;

    public DiagnosticsViewModel(
        IDiagnosticModuleRegistry registry,
        DiagnosticContext context,
        IInspectionSession session,
        ILogger<DiagnosticsViewModel> logger)
    {
        _registry = registry;
        _context = context;
        _session = session;
        _logger = logger;

        Modules = new ObservableCollection<DiagnosticItemViewModel>();
        GroupedView = CollectionViewSource.GetDefaultView(Modules);
        GroupedView.GroupDescriptions.Add(new PropertyGroupDescription(nameof(DiagnosticItemViewModel.Category)));
    }

    public override string Title => "Diagnostics";
    public override string Glyph => "";

    public ObservableCollection<DiagnosticItemViewModel> Modules { get; }
    public ICollectionView GroupedView { get; }

    protected override Task LoadAsync()
    {
        if (Modules.Count == 0)
        {
            foreach (var module in _registry.Modules)
            {
                Modules.Add(new DiagnosticItemViewModel(module, _context, _session));
            }
        }

        return Task.CompletedTask;
    }

    [RelayCommand]
    private async Task RunAllAsync()
    {
        IsRunningAll = true;
        StatusMessage = "Running all diagnostics…";
        try
        {
            foreach (var module in Modules)
            {
                await module.RunAsync().ConfigureAwait(true);
            }

            StatusMessage = "All diagnostics complete.";
        }
        finally
        {
            IsRunningAll = false;
        }
    }

    [RelayCommand]
    private void LaunchMemoryDiagnostic()
    {
        try
        {
            // Windows Memory Diagnostic scheduler.
            Process.Start(new ProcessStartInfo("mdsched.exe") { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not launch Windows Memory Diagnostic.");
            StatusMessage = "Could not launch Windows Memory Diagnostic.";
        }
    }
}
