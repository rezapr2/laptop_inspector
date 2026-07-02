namespace LaptopInspector.App.Infrastructure;

public enum AppTheme
{
    Dark,
    Light,
}

/// <summary>Swaps the merged colour dictionary at runtime (Dark / Light).</summary>
public interface IThemeService
{
    AppTheme Current { get; }
    event EventHandler<AppTheme>? ThemeChanged;
    void SetTheme(AppTheme theme);
    void Toggle();
}
