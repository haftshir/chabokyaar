using System.Globalization;
using System.Windows.Data;
using Chabokyaar.UI.Helpers;

namespace Chabokyaar.UI.Converters;

public sealed class PageRangeConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values[0] is not int number || values[1] is not int size || values[2] is not int total ||
            number < 1 || size < 1 || total <= 0)
            return "نمایش ۰ رکورد";

        var first = (long)(number - 1) * size + 1;
        var last = Math.Min(first + size - 1, total);
        return first > last
            ? $"نمایش ۰ از {PersianDigits.FormatNumber(total)} رکورد"
            : $"نمایش {PersianDigits.FormatNumber(first)} تا {PersianDigits.FormatNumber(last)} از {PersianDigits.FormatNumber(total)} رکورد";
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
