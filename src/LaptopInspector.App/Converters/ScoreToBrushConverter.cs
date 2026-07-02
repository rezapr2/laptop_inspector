using System.Globalization;
using System.Windows.Data;

namespace LaptopInspector.App.Converters;

/// <summary>Maps a 0–100 score to green / amber / red.</summary>
public sealed class ScoreToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var score = System.Convert.ToDouble(value, culture);
        return ThemeBrush.Resolve(score switch
        {
            >= 75 => ThemeBrush.Success,
            >= 50 => ThemeBrush.Warning,
            _ => ThemeBrush.Danger,
        });
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
