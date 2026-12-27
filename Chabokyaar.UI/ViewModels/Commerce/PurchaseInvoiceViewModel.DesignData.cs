using Chabokyaar.Application.Modules.Commerce.DTOs;
using Core.Catalog.ValueObjects;

namespace Chabokyaar.UI.ViewModels.Commerce;

public sealed partial class PurchaseInvoiceViewModel
{
    private void LoadDesignData()
    {
        InvoiceNumber = "P-1405-0118";
        InvoiceDate = DateTime.Today;
        Warehouses =
        [
            new PurchaseWarehouseOptionDto(Guid.NewGuid(), "WH-PUR", "انبار مرکزی خرید", true),
            new PurchaseWarehouseOptionDto(Guid.NewGuid(), "WH-GEN", "انبار فروش", false)
        ];
        SelectedDefaultWarehouse = Warehouses[0];
        SelectedSupplier = new PurchaseSupplierCardDto(
            Guid.NewGuid(),
            "پخش عطر آریا",
            "09121112233",
            12_000_000m);

        Lines.Clear();
        Lines.Add(new PurchaseCartLineItem(
            1,
            new PurchaseLineInputDto(Guid.NewGuid(), "اونتوس کرید", "گرم", "A++", 100m, 450_000m, 500_000m, Warehouses[0].WarehouseId),
            Warehouses[0].Name,
            _ => { },
            () => { }));
        Lines.Add(new PurchaseCartLineItem(
            2,
            new PurchaseLineInputDto(Guid.NewGuid(), "بطری کریستال ۵۰ میل", "عدد", null, 50m, 320_000m, null, Warehouses[0].WarehouseId),
            Warehouses[0].Name,
            _ => { },
            () => { }));

        PaymentChannels.Clear();
        PaymentChannels.Add(new PurchasePaymentLineItem(PurchasePaymentMethodKind.Pos, "کارتخوان", Guid.NewGuid(), () => { }) { IsSelected = true, AmountTomans = 6_100_000m });
        PaymentChannels.Add(new PurchasePaymentLineItem(PurchasePaymentMethodKind.Cash, "نقد", Guid.NewGuid(), () => { }));
        PaymentChannels.Add(new PurchasePaymentLineItem(PurchasePaymentMethodKind.CardToCard, "کارت‌به‌کارت", Guid.NewGuid(), () => { }));
        PaymentChannels.Add(new PurchasePaymentLineItem(PurchasePaymentMethodKind.BankTransfer, "حواله بانکی", Guid.NewGuid(), () => { }));
        PaymentChannels.Add(new PurchasePaymentLineItem(PurchasePaymentMethodKind.PayableCheque, "چک پرداختنی", null, () => { }));
    }
}
