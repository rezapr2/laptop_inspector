using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace LaptopInspector.App.Converters;

/// <summary>Wraps a <see cref="Color"/> in a <see cref="SolidColorBrush"/> for backgrounds.</summary>
public sealed class ColorToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is Color color ? new SolidColorBrush(color) : Brushes.Transparent;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is SolidColorBrush brush ? brush.Color : Colors.Transparent;
}
