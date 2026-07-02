using System.Globalization;
using System.Windows.Data;

namespace LaptopInspector.App.Converters;

/// <summary>Converts a relative key width (1.0 = one unit) into device pixels.</summary>
public sealed class KeyWidthConverter : IValueConverter
{
    private const double UnitSize = 42.0;

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        System.Convert.ToDouble(value, culture) * UnitSize;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
