using System.Globalization;
using System.Windows;
using System.Windows.Data;
using Chabokyaar.UI.Helpers;

namespace Chabokyaar.UI.Converters;

public sealed class MetricNumberConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values[0] is not decimal number)
            return "—";

        var format = values[1] as string ?? "N0";
        return PersianDigits.ToFa(number.ToString(format, CultureInfo.InvariantCulture));
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
