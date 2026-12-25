using System.Globalization;
using Chabokyaar.UI.Helpers;

namespace Chabokyaar.UI.Views.Components;

internal static class NumericInputText
{
    private const string DecimalPlaces = ".############################";

    public static bool TryParse(string text, bool allowFraction, bool allowNegative, out decimal? value)
    {
        var raw = WithoutGrouping(text).Trim();
        var normalized = string.Concat(raw.Select(character => character switch
        {
            >= '۰' and <= '۹' => (char)('0' + character - '۰'),
            >= '٠' and <= '٩' => (char)('0' + character - '٠'),
            '٫' => '.',
            '−' => '-',
            _ => character
        }));

        value = null;
        if ((!allowNegative && normalized.Contains('-')) || (!allowFraction && normalized.Contains('.')))
            return false;

        if (normalized is "" or "-" or "." or "-.")
            return true;

        var styles = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;
        if (!decimal.TryParse(normalized, styles, CultureInfo.InvariantCulture, out var parsed))
            return false;

        value = parsed;
        return true;
    }

    public static string Format(decimal? value, bool editing)
    {
        if (value is null)
            return "";

        var format = (editing ? "0" : "#,0") + DecimalPlaces;
        return PersianDigits.ToFa(value.Value.ToString(format, CultureInfo.InvariantCulture));
    }

    public static string WithoutGrouping(string text)
        => text.Replace("٬", "").Replace(",", "");
}
