using System.Globalization;
using System.Windows;
using System.Windows.Data;
namespace Chabokyaar.UI.Converters;
public sealed class IntToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => int.TryParse(value?.ToString(), out var current) && int.TryParse(parameter?.ToString(), out var expected) && current == expected ? Visibility.Visible : Visibility.Collapsed;
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}
