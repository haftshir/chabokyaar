using System.Globalization;

namespace Chabokyaar.UI.Helpers;

public static class PersianDigits
{
    private static readonly char[] Fa = { '۰','۱','۲','۳','۴','۵','۶','۷','۸','۹' };

    public static string FormatNumber(long n)
    {
        var s = n.ToString("N0", CultureInfo.InvariantCulture);
        return ToFa(s);
    }

    public static string FormatMoney(decimal n)
        => ToFa(n.ToString("N0", CultureInfo.InvariantCulture));

    public static string FormatQuantity(decimal n)
    {
        string formatted = n == Math.Truncate(n)
            ? n.ToString("N0", CultureInfo.InvariantCulture)
            : n.ToString("N2", CultureInfo.InvariantCulture);
        return ToFa(formatted);
    }

    public static string ToFa(string s)
    {
        var chars = s.ToCharArray();
        for (int i = 0; i < chars.Length; i++)
            if (chars[i] >= '0' && chars[i] <= '9')
                chars[i] = Fa[chars[i] - '0'];
        return new string(chars).Replace(',', '٬').Replace('.', '٫');
    }

    public static string ToEn(string s)
    {
        if (string.IsNullOrEmpty(s)) return s;
        var chars = s.ToCharArray();
        for (int i = 0; i < chars.Length; i++)
        {
            if (chars[i] >= '۰' && chars[i] <= '۹')
                chars[i] = (char)('0' + (chars[i] - '۰'));
            else if (chars[i] == '٬' || chars[i] == ',')
                chars[i] = '.';
            else if (chars[i] == '٫')
                chars[i] = '.';
        }
        return new string(chars);
    }
}
