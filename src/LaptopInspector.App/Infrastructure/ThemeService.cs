using System.Windows;

namespace LaptopInspector.App.Infrastructure;

/// <summary>
/// Runtime theme switcher. Locates the colour <see cref="ResourceDictionary"/>
/// in the merged application resources and replaces it, so every DynamicResource
/// brush updates instantly without recreating windows.
/// </summary>
public sealed class ThemeService : IThemeService
{
    private const string DarkSource = "/Themes/Colors.Dark.xaml";
    private const string LightSource = "/Themes/Colors.Light.xaml";

    public AppTheme Current { get; private set; } = AppTheme.Dark;

    public event EventHandler<AppTheme>? ThemeChanged;

    public void Toggle() => SetTheme(Current == AppTheme.Dark ? AppTheme.Light : AppTheme.Dark);

    public void SetTheme(AppTheme theme)
    {
        var newSource = theme == AppTheme.Dark ? DarkSource : LightSource;
        var dictionaries = Application.Current.Resources.MergedDictionaries;

        var existing = dictionaries.FirstOrDefault(d =>
            d.Source is not null &&
            (d.Source.OriginalString.EndsWith("Colors.Dark.xaml", StringComparison.OrdinalIgnoreCase)
             || d.Source.OriginalString.EndsWith("Colors.Light.xaml", StringComparison.OrdinalIgnoreCase)));

        var replacement = new ResourceDictionary { Source = new Uri(newSource, UriKind.Relative) };

        if (existing is not null)
        {
            var index = dictionaries.IndexOf(existing);
            dictionaries[index] = replacement;
        }
        else
        {
            dictionaries.Insert(0, replacement);
        }

        Current = theme;
        ThemeChanged?.Invoke(this, theme);
    }
}
