using System.Windows;
using System.Windows.Media;

namespace LaptopInspector.App.Converters;

/// <summary>Resolves a themed <see cref="Brush"/> by resource key with a safe fallback.</summary>
internal static class ThemeBrush
{
    public static Brush Resolve(string key) =>
        Application.Current?.TryFindResource(key) as Brush ?? Brushes.Gray;

    public const string Success = "SuccessBrush";
    public const string Warning = "WarningBrush";
    public const string Danger = "DangerBrush";
    public const string TextSecondary = "TextSecondaryBrush";
    public const string Accent = "AccentBrush";
}
