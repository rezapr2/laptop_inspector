using System.Globalization;
using System.Windows.Data;
using LaptopInspector.Core.Models;

namespace LaptopInspector.App.Converters;

/// <summary>Maps a <see cref="DiagnosticStatus"/> to a status colour.</summary>
public sealed class DiagnosticStatusToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        ThemeBrush.Resolve(value switch
        {
            DiagnosticStatus.Passed => ThemeBrush.Success,
            DiagnosticStatus.Warning => ThemeBrush.Warning,
            DiagnosticStatus.Failed => ThemeBrush.Danger,
            DiagnosticStatus.Running => ThemeBrush.Accent,
            _ => ThemeBrush.TextSecondary,
        });

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
