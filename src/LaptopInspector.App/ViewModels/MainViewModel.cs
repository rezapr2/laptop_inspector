using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LaptopInspector.App.Infrastructure;

namespace LaptopInspector.App.ViewModels;

/// <summary>
/// Shell view-model. Owns the sidebar items, drives navigation and exposes the
/// theme toggle. The window binds its content host to
/// <c>Navigation.CurrentViewModel</c>.
/// </summary>
public sealed partial class MainViewModel : ObservableObject
{
    private readonly IThemeService _theme;

    [ObservableProperty]
    private NavigationItem? _selectedItem;

    [ObservableProperty]
    private bool _isDarkTheme = true;

    public MainViewModel(INavigationService navigation, IThemeService theme)
    {
        Navigation = navigation;
        _theme = theme;
        _isDarkTheme = theme.Current == AppTheme.Dark;

        NavigationItems = new ObservableCollection<NavigationItem>(BuildItems());

        // Land on the dashboard.
        SelectedItem = NavigationItems.FirstOrDefault();
    }

    public INavigationService Navigation { get; }

    public ObservableCollection<NavigationItem> NavigationItems { get; }

    partial void OnSelectedItemChanged(NavigationItem? value)
    {
        if (value is not null)
        {
            // Fire-and-forget: navigation handles its own exceptions/logging.
            _ = Navigation.NavigateToAsync(value.Target);
        }
    }

    [RelayCommand]
    private void ToggleTheme()
    {
        _theme.Toggle();
        IsDarkTheme = _theme.Current == AppTheme.Dark;
    }

    // Glyphs are Segoe MDL2 Assets / Segoe Fluent Icons code points.
    private static IEnumerable<NavigationItem> BuildItems() =>
    [
        new() { Title = "Dashboard", Glyph = "", Target = typeof(DashboardViewModel), Group = "Overview" },
        new() { Title = "Processor", Glyph = "", Target = typeof(CpuViewModel), Group = "Hardware" },
        new() { Title = "Battery", Glyph = "", Target = typeof(BatteryViewModel), Group = "Hardware" },
        new() { Title = "Storage", Glyph = "", Target = typeof(StorageViewModel), Group = "Hardware" },
        new() { Title = "Sensors", Glyph = "", Target = typeof(SensorsViewModel), Group = "Hardware" },
        new() { Title = "Diagnostics", Glyph = "", Target = typeof(DiagnosticsViewModel), Group = "Tests" },
        new() { Title = "Display Test", Glyph = "", Target = typeof(DisplayTestViewModel), Group = "Tests" },
        new() { Title = "Keyboard Test", Glyph = "", Target = typeof(KeyboardTestViewModel), Group = "Tests" },
        new() { Title = "Checklist", Glyph = "", Target = typeof(ChecklistViewModel), Group = "Inspection" },
        new() { Title = "Report", Glyph = "", Target = typeof(ReportViewModel), Group = "Inspection" },
    ];
}
