using System.Globalization;
using System.Windows.Data;
using LaptopInspector.Core.Services.Formatting;

namespace LaptopInspector.App.Converters;

/// <summary>Formats a byte count (long) as a human-readable size.</summary>
public sealed class BytesConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is null ? "—" : HumanReadable.Bytes(System.Convert.ToInt64(value, culture));

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
