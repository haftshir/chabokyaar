using Chabokyaar.Application.Modules.Commerce.DTOs;

namespace Chabokyaar.UI.ViewModels.Commerce;

public sealed class SupplierBalancePlaceholderViewModel
{
    public SupplierBalancePlaceholderViewModel()
        : this(new PurchaseSupplierCardDto(Guid.NewGuid(), "پخش عطر آریا", "09121234567", 12_000_000m))
    {
    }

    public SupplierBalancePlaceholderViewModel(PurchaseSupplierCardDto supplier)
    {
        SupplierName = supplier.FullName;
        PreviousDebtText = supplier.PreviousDebtRials switch
        {
            > 0m => $"{SalesFormatting.FormatTomansWithUnit(supplier.PreviousDebtRials)} (بدهکار)",
            < 0m => $"{SalesFormatting.FormatTomansWithUnit(-supplier.PreviousDebtRials)} (بستانکار)",
            _ => "۰ تومان (تسویه)"
        };
    }

    public string SupplierName { get; }
    public string PreviousDebtText { get; }
    public string NoticeText => "دفتر معین تفصیلی تأمین‌کنندگان در فاز حسابداری (ACC-01) متصل می‌شود. مبلغ بالا ماندهٔ فعلی ثبت‌شده در سامانه است.";
}
