using Core.Commerce.Entities;
using Core.Commerce.Exceptions;
using Core.Commerce.ValueObjects;
using Core.SharedKernel;
using Core.SharedKernel.Ids;

namespace Core.UnitTests.Commerce;

public sealed class PurchaseAndReturnTests
{
    private static readonly DateTimeOffset ConfirmTime = new(2026, 12, 27, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset DeliveryTime = ConfirmTime.AddMinutes(5);
    private static readonly DateTimeOffset ReturnTime = DeliveryTime.AddHours(1);

    [Fact]
    public void PurchaseLineStoresOptionalReplacementPriceAndRejectsSaleInvoice()
    {
        var purchase = Invoice.DraftPurchase(Supplier());
        var line = purchase.AddPurchaseLine(
            NewItem(),
            "اسانس ساواج",
            "میلی‌لیتر",
            100m,
            new Money(50_000m),
            new Money(75_000m));

        Assert.Equal(new Money(5_000_000m), line.Total);
        Assert.Equal(new Money(75_000m), line.OptionalReplacementPrice);

        var sale = Invoice.DraftSale(Customer());
        Assert.Throws<CommerceDomainException>(() =>
            sale.AddPurchaseLine(NewItem(), "اسانس", "میلی‌لیتر", 10m, new Money(1000m)));
    }

    [Fact]
    public void PurchaseSettlementSupportsCreditPayableChequeAndOverpaymentForPreviousDebt()
    {
        var purchase = Invoice.DraftPurchase(Supplier());
        purchase.AddPurchaseLine(NewItem(), "بطری ۵۰ میل", "عدد", 10m, new Money(100_000m));

        // 1. Paying with cash + payable cheque keeps liability for cheque + credit
        var chequeSettlement = new PurchaseSettlement(
            totalPayable: purchase.TotalPayable,
            cashOrBankPaid: new Money(300_000m),
            payableChequeAmount: new Money(500_000m),
            previousSupplierDebt: Money.Zero);

        Assert.Equal(new Money(800_000m), chequeSettlement.TotalPaid);
        Assert.Equal(new Money(200_000m), chequeSettlement.CreditRemaining);
        Assert.Equal(Money.Zero, chequeSettlement.ExcessDebtPayment);
        Assert.Equal(new Money(700_000m), chequeSettlement.TotalSupplierLiability);

        purchase.ConfirmPurchase(ConfirmTime, chequeSettlement);
        Assert.Equal(InvoiceStatus.Confirmed, purchase.Status);
        Assert.Equal(new Money(200_000m), purchase.CreditAtConfirmation);

        // 2. Overpaying when previous supplier debt exists
        var secondPurchase = Invoice.DraftPurchase(Supplier());
        secondPurchase.AddPurchaseLine(NewItem(), "فیکساتور", "میلی‌لیتر", 1000m, new Money(1_000m));

        var excessSettlement = new PurchaseSettlement(
            totalPayable: secondPurchase.TotalPayable,
            cashOrBankPaid: new Money(1_500_000m),
            payableChequeAmount: Money.Zero,
            previousSupplierDebt: new Money(800_000m));

        Assert.Equal(Money.Zero, excessSettlement.CreditRemaining);
        Assert.Equal(new Money(500_000m), excessSettlement.ExcessDebtPayment);

        // 3. Overpaying beyond previous debt without explicit prepayment approval is rejected
        Assert.Throws<CommerceDomainException>(() => new PurchaseSettlement(
            totalPayable: secondPurchase.TotalPayable,
            cashOrBankPaid: new Money(2_000_000m),
            payableChequeAmount: Money.Zero,
            previousSupplierDebt: new Money(500_000m),
            allowAdvancePrepayment: false));

        var advanceApproved = new PurchaseSettlement(
            totalPayable: secondPurchase.TotalPayable,
            cashOrBankPaid: new Money(2_000_000m),
            payableChequeAmount: Money.Zero,
            previousSupplierDebt: new Money(500_000m),
            allowAdvancePrepayment: true);
        Assert.Equal(new Money(1_000_000m), advanceApproved.ExcessDebtPayment);
    }

    [Fact]
    public void FullSaleReturnReversesProRataTotalsAndSupportsShowcaseOrWasteForFragranceBlend()
    {
        var sale = Invoice.DraftSale(Customer());
        var blendLine = sale.AddLine(NewItem(), "عطر ترکیبی ساواج ۵۰ میل", "عدد", 1m, new Money(2_000_000m));
        var cologneLine = sale.AddLine(NewItem(), "ادکلن شرکتی", "عدد", 1m, new Money(1_000_000m));
        sale.SetDiscount(Discount.Percent(10m));
        sale.SelectTaxRate(new InvoiceTaxRate(10m));
        sale.Confirm(ConfirmTime, Money.Zero);
        sale.MarkDelivered(DeliveryTime);

        // Fragrance blend cannot be restocked to raw essence/fixative inventory
        Assert.Throws<CommerceDomainException>(() => InvoiceReturn.Create(
            sale,
            ReturnScope.Full,
            [
                new ReturnLineRequest(blendLine.Id, 1m, ReturnLineDisposition.RestockToInventory, IsFragranceBlend: true),
                new ReturnLineRequest(cologneLine.Id, 1m, ReturnLineDisposition.RestockToInventory)
            ],
            ReturnSettlementMode.ImmediateRefund,
            sale.TotalPayable,
            ReturnTime));

        var fullReturn = InvoiceReturn.Create(
            sale,
            ReturnScope.Full,
            [
                new ReturnLineRequest(blendLine.Id, 1m, ReturnLineDisposition.ConvertToShowcaseReadyProduct, IsFragranceBlend: true),
                new ReturnLineRequest(cologneLine.Id, 1m, ReturnLineDisposition.RecordAsWaste)
            ],
            ReturnSettlementMode.ImmediateRefund,
            sale.TotalPayable,
            ReturnTime);

        Assert.Equal(sale.TotalPayable, fullReturn.TotalNetRefund);
        Assert.Equal(Money.Zero, fullReturn.BalanceAdjustmentAmount);

        sale.RecordFullReturn(fullReturn.Id);
        Assert.Equal(InvoiceStatus.Returned, sale.Status);
        Assert.Equal(fullReturn.Id, sale.AdjustmentId);
    }

    [Fact]
    public void PartialSaleReturnEnforcesWalkInRefundAndAdjustsNamedPartyBalance()
    {
        var walkInSale = Invoice.DraftSale(InvoiceParty.WalkIn(PartyId.New()));
        var itemLine = walkInSale.AddLine(NewItem(), "دئودورانت", "عدد", 2m, new Money(100_000m));
        walkInSale.Confirm(ConfirmTime, Money.Zero);
        walkInSale.MarkDelivered(DeliveryTime);

        // Walk-in customer must receive immediate refund, not balance adjustment
        Assert.Throws<CommerceDomainException>(() => InvoiceReturn.Create(
            walkInSale,
            ReturnScope.Partial,
            [new ReturnLineRequest(itemLine.Id, 1m, ReturnLineDisposition.RestockToInventory)],
            ReturnSettlementMode.AdjustPartyBalance,
            Money.Zero,
            ReturnTime));

        var walkInReturn = InvoiceReturn.Create(
            walkInSale,
            ReturnScope.Partial,
            [new ReturnLineRequest(itemLine.Id, 1m, ReturnLineDisposition.RestockToInventory)],
            ReturnSettlementMode.ImmediateRefund,
            new Money(100_000m),
            ReturnTime);
        walkInSale.RecordPartialReturn(walkInReturn.Id);
        Assert.Equal(InvoiceStatus.Delivered, walkInSale.Status);
        Assert.Single(walkInSale.PartialReturnIds);

        // Named customer partial return can adjust party balance
        var namedSale = Invoice.DraftSale(Customer());
        var namedLine = namedSale.AddLine(NewItem(), "مام رول", "عدد", 2m, new Money(150_000m));
        namedSale.SetDiscount(Discount.Fixed(new Money(30_000m)));
        namedSale.Confirm(ConfirmTime, new Money(150_000m));
        namedSale.MarkDelivered(DeliveryTime);

        var partialReturn = InvoiceReturn.Create(
            namedSale,
            ReturnScope.Partial,
            [new ReturnLineRequest(namedLine.Id, 1m, ReturnLineDisposition.RestockToInventory)],
            ReturnSettlementMode.AdjustPartyBalance,
            Money.Zero,
            ReturnTime);

        Assert.Equal(new Money(135_000m), partialReturn.TotalNetRefund);
        Assert.Equal(new Money(135_000m), partialReturn.BalanceAdjustmentAmount);
    }

    [Fact]
    public void PurchaseReturnRejectsShowcaseConversionAndSupportsSupplierCreditOrRefund()
    {
        var purchase = Invoice.DraftPurchase(Supplier());
        var line = purchase.AddPurchaseLine(NewItem(), "بطری ۳۰ میل", "عدد", 10m, new Money(50_000m));
        purchase.ConfirmPurchase(
            ConfirmTime,
            new PurchaseSettlement(purchase.TotalPayable, purchase.TotalPayable, Money.Zero, Money.Zero));
        purchase.MarkDelivered(DeliveryTime);

        Assert.Throws<CommerceDomainException>(() => InvoiceReturn.Create(
            purchase,
            ReturnScope.Partial,
            [new ReturnLineRequest(line.Id, 2m, ReturnLineDisposition.ConvertToShowcaseReadyProduct, IsFragranceBlend: true)],
            ReturnSettlementMode.AdjustPartyBalance,
            Money.Zero,
            ReturnTime));

        var purchaseReturn = InvoiceReturn.Create(
            purchase,
            ReturnScope.Partial,
            [new ReturnLineRequest(line.Id, 4m, ReturnLineDisposition.RestockToInventory)],
            ReturnSettlementMode.AdjustPartyBalance,
            Money.Zero,
            ReturnTime);

        Assert.Equal(new Money(200_000m), purchaseReturn.TotalNetRefund);
        Assert.Equal(new Money(200_000m), purchaseReturn.BalanceAdjustmentAmount);
        purchase.RecordPartialReturn(purchaseReturn.Id);
        Assert.Single(purchase.PartialReturnIds);
    }

    private static CatalogItemId NewItem() => new(Guid.NewGuid());
    private static InvoiceParty Supplier() => InvoiceParty.Named(PartyId.New(), "تأمین‌کننده عطر تهران");
    private static InvoiceParty Customer() => InvoiceParty.Named(PartyId.New(), "مشتری فروشگاه");
}
