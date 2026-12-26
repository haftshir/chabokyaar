using System.Globalization;
using Chabokyaar.Application.Modules.Commerce.DTOs;
using Chabokyaar.UI.Helpers;
using Chabokyaar.UI.Views.Components;
using Core.Commerce.Entities;

namespace Chabokyaar.UI.ViewModels.Commerce;

public sealed record TransactionHistoryRow(TransactionHistoryRowDto Source)
{
    public string KindText => Source.Kind switch
    {
        InvoiceKind.Purchase => "خرید",
        InvoiceKind.Sale => "فروش",
        _ => "نامشخص"
    };

    public BadgeTone KindTone => Source.Kind == InvoiceKind.Sale ? BadgeTone.Info : BadgeTone.Neutral;
    public string StatusText => StatusLabel(Source.Status);
    public string TotalText => PersianDigits.ToFa(
        Source.TotalRials.ToString("#,##0.############################", CultureInfo.InvariantCulture));

    public string DateText
    {
        get
        {
            var calendar = new PersianCalendar();
            var date = Source.TransactionDate.ToDateTime(TimeOnly.MinValue);
            var value = FormattableString.Invariant(
                $"{calendar.GetYear(date):0000}/{calendar.GetMonth(date):00}/{calendar.GetDayOfMonth(date):00}");
            return PersianDigits.ToFa(value);
        }
    }

    public BadgeTone StatusTone => Source.Status switch
    {
        InvoiceStatus.Confirmed or InvoiceStatus.Delivered => BadgeTone.Success,
        InvoiceStatus.Draft or InvoiceStatus.Returned => BadgeTone.Warning,
        InvoiceStatus.Cancelled => BadgeTone.Danger,
        _ => BadgeTone.Neutral
    };

    internal static string StatusLabel(InvoiceStatus status) => status switch
    {
        InvoiceStatus.Draft => "پیش‌نویس",
        InvoiceStatus.Confirmed => "قطعی",
        InvoiceStatus.Delivered => "تحویل‌شده",
        InvoiceStatus.Cancelled => "باطل‌شده",
        InvoiceStatus.Returned => "مرجوع‌شده",
        _ => "نامشخص"
    };
}

public sealed record TransactionFilterOption<T>(T? Value, string Label) where T : struct;
