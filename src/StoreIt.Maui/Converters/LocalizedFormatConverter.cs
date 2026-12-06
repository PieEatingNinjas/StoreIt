using System.Globalization;
using Microsoft.Maui.Controls;

namespace StoreIt.Maui.Converters;

public sealed class LocalizedFormatConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length < 2 || values[0] is not string format ||
            values.Skip(1).Any(value => value == BindableProperty.UnsetValue))
        {
            return BindableProperty.UnsetValue;
        }

        return string.Format(CultureInfo.CurrentCulture, format, values[1..]);
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
