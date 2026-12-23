using System.Globalization;
using Chabokyaar.UI.Helpers;

namespace Chabokyaar.UI.ViewModels.Treasury;

internal static class TreasuryUiFormatting
{
    public static string Money(decimal value) => PersianDigits.ToFa(value.ToString("#,##0", CultureInfo.InvariantCulture));
    public static string Date(DateTimeOffset value) => PersianDigits.ToFa(value.LocalDateTime.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture));
    public static string Kind(Chabokyaar.Application.Modules.Treasury.DTOs.TreasuryEntryKind kind) => kind switch
    {
        Chabokyaar.Application.Modules.Treasury.DTOs.TreasuryEntryKind.Receipt => "دریافت",
        Chabokyaar.Application.Modules.Treasury.DTOs.TreasuryEntryKind.Payment => "پرداخت",
        Chabokyaar.Application.Modules.Treasury.DTOs.TreasuryEntryKind.Transfer => "انتقال",
        _ => "معکوس"
    };
}
