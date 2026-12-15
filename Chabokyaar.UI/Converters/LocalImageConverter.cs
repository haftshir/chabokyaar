using System.Collections.Concurrent;
using System.Globalization;
using System.IO;
using System.Windows.Data;
using System.Windows.Media.Imaging;

namespace Chabokyaar.UI.Converters;

/// <summary>
/// مسیر فایل محلی → BitmapImage (با کش، برای جلوگیری از I/O تکراری).
/// اگر فایل وجود نداشته باشد، null برمی‌گرداند — XAML fallback نشان می‌دهد.
/// </summary>
public sealed class LocalImageConverter : IValueConverter
{
    private static readonly ConcurrentDictionary<string, BitmapImage?> Cache = new(StringComparer.Ordinal);

    public object? Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not string path || string.IsNullOrWhiteSpace(path)) return null;
        return Cache.GetOrAdd(path, LoadImage);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();

    private static BitmapImage? LoadImage(string path)
    {
        try
        {
            bool isRemote = Uri.TryCreate(path, UriKind.Absolute, out var remote) &&
                (remote.Scheme == Uri.UriSchemeHttps || remote.Scheme == Uri.UriSchemeHttp);
            if (!isRemote && !File.Exists(path)) return null;
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.UriSource = isRemote ? remote! : new Uri(path, UriKind.Absolute);
            bmp.EndInit();
            if (bmp.CanFreeze) bmp.Freeze();
            return bmp;
        }
        catch
        {
            return null;
        }
    }
}