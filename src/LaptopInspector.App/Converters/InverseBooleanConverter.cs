using System.Globalization;
using System.Windows.Data;

namespace LaptopInspector.App.Converters;

/// <summary>Negates a boolean (e.g. IsEnabled = not IsBusy).</summary>
public sealed class InverseBooleanConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is not true;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is not true;
}
