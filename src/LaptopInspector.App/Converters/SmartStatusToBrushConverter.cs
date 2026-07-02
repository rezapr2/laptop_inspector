using System.Globalization;
using System.Windows.Data;
using LaptopInspector.Core.Models;

namespace LaptopInspector.App.Converters;

/// <summary>Maps a drive <see cref="SmartStatus"/> to a status colour.</summary>
public sealed class SmartStatusToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        ThemeBrush.Resolve(value switch
        {
            SmartStatus.Ok => ThemeBrush.Success,
            SmartStatus.Warning => ThemeBrush.Warning,
            SmartStatus.Failing => ThemeBrush.Danger,
            _ => ThemeBrush.TextSecondary,
        });

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
