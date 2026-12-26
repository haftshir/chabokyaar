using Chabokyaar.Application.Modules.Commerce.DTOs;

namespace Chabokyaar.UI.ViewModels.Commerce;

public sealed partial class SalesInvoiceViewModel
{
    partial void LoadDesignData()
    {
        InvoiceNumber = "F-1405-0842";
        InvoiceDate = DateTime.Today;
        WarehouseTitle = "انبار فروش مرکزی";
        SelectedCustomer = new SalesCustomerCardDto(Guid.NewGuid(), "مشتری رهگذر", null, 0m, true);
        TaxRates =
        [
            new TaxRateOptionDto(Guid.NewGuid(), "مالیات بر ارزش افزوده (۱۰٪)", 10m, true),
            new TaxRateOptionDto(Guid.NewGuid(), "معاف از مالیات (۰٪)", 0m, false)
        ];
        SelectedTaxRate = TaxRates[0];

        Lines.Add(new SalesCartLineItem(1, new SalesInvoiceLineInputDto(
            Guid.NewGuid(),
            "کرید اونتوس A++ • شیشه ۵۰ میل • ۶۰٪",
            "عدد",
            1m,
            9_000_000m,
            SalesLineKind.PerfumeSingle)));

        PaymentChannels.Add(new SalesPaymentLineItem(new SalesPaymentChannelDto(
            SalesPaymentMethodKind.Pos, "کارتخوان", Guid.NewGuid(), "پایانه اصلی", true, null))
        {
            IsSelected = true,
            AmountTomans = 990_000m
        });
        PaymentChannels.Add(new SalesPaymentLineItem(new SalesPaymentChannelDto(
            SalesPaymentMethodKind.Cash, "نقد", Guid.NewGuid(), "صندوق فروش", true, null)));
        PaymentChannels.Add(new SalesPaymentLineItem(new SalesPaymentChannelDto(
            SalesPaymentMethodKind.Cheque, "چک", null, null, false, "در دست اقدام")));

        Loaded = true;
    }
}
