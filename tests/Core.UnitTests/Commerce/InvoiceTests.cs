using Core.Commerce.Entities;
using Core.Commerce.Exceptions;
using Core.Commerce.ValueObjects;
using Core.SharedKernel;
using Core.SharedKernel.Ids;

namespace Core.UnitTests.Commerce;

public sealed class InvoiceTests
{
    private static readonly DateTimeOffset Confirmation = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void SaleCalculatesWholeInvoiceDiscountAndSelectedTaxInRials()
    {
        var invoice = Invoice.DraftSale(NamedParty());
        invoice.AddLine(NewItem(), "اسانس", "میلی‌لیتر", 2.5m, new Money(100.4m));
        invoice.AddLine(NewItem(), "بطری", "عدد", 1m, new Money(49m));
        invoice.SetDiscount(Discount.Percent(12.5m));
        invoice.SelectTaxRate(new InvoiceTaxRate(10m));
        invoice.Confirm(Confirmation, new Money(100m));

        Assert.Equal(new Money(300m), invoice.Subtotal);
        Assert.Equal(new Money(37.5m), invoice.DiscountAmount);
        Assert.Equal(new Money(26.25m), invoice.TaxAmount);
        Assert.Equal(new Money(288.75m), invoice.TotalPayable);
        Assert.Equal(new Money(100m), invoice.CreditAtConfirmation);
        Assert.Equal(10m, invoice.TaxRate.Percentage);
    }

    [Fact]
    public void DraftAcceptsEitherUnitPriceOrAnExactLineTotal()
    {
        var invoice = Invoice.DraftSale(NamedParty());
        var line = invoice.AddLine(NewItem(), "اسانس", "میلی‌لیتر", 3m, new Money(20m));

        invoice.ChangeLineTotal(line.Id, new Money(100m));
        var updated = Assert.Single(invoice.Lines);
        Assert.Equal(100m / 3m, updated.UnitPrice.Rials);
        Assert.Equal(new Money(100m), invoice.Subtotal);

        invoice.ChangeUnitPrice(line.Id, new Money(40.25m));
        Assert.Equal(new Money(120.75m), invoice.TotalPayable);
        Assert.Equal(new Money(20m), line.UnitPrice);
    }

    [Fact]
    public void RejectedEditKeepsPreviousLinesAndAmounts()
    {
        var invoice = Invoice.DraftPurchase(NamedParty());
        var line = invoice.AddLine(NewItem(), "بطری", "عدد", 2m, new Money(50m));
        invoice.SetDiscount(Discount.Fixed(new Money(75m)));

        Assert.Throws<CommerceDomainException>(() => invoice.ChangeLineTotal(line.Id, new Money(74m)));
        Assert.Throws<CommerceDomainException>(() => invoice.RemoveLine(line.Id));

        Assert.Equal(InvoiceKind.Purchase, invoice.Kind);
        Assert.Same(line, Assert.Single(invoice.Lines));
        Assert.Equal(new Money(25m), invoice.TotalPayable);
    }

    [Fact]
    public void WalkInSaleRejectsCreditAndCanStillConfirmWithoutIt()
    {
        var walkInId = PartyId.New();
        var invoice = Invoice.DraftSale(InvoiceParty.WalkIn(walkInId));
        invoice.AddLine(NewItem(), "ادکلن", "عدد", 1m, new Money(120m));

        Assert.Throws<CommerceDomainException>(() => invoice.Confirm(Confirmation, new Money(1m)));
        Assert.Equal(InvoiceStatus.Draft, invoice.Status);
        Assert.Null(invoice.ConfirmedOn);

        invoice.Confirm(Confirmation, Money.Zero);
        Assert.Equal(InvoiceStatus.Confirmed, invoice.Status);
        Assert.Equal(walkInId, invoice.Party.Id);
        Assert.Equal("رهگذر", invoice.Party.DisplayName);
        Assert.Throws<CommerceDomainException>(() => Invoice.DraftPurchase(InvoiceParty.WalkIn(walkInId)));
    }

    [Fact]
    public void ConfirmedInvoicePreservesCatalogSnapshotAndRequiresIndependentReversal()
    {
        var invoice = Invoice.DraftSale(NamedParty());
        var itemId = NewItem();
        var line = invoice.AddLine(itemId, "ادکلن قدیمی", "عدد", 1m, new Money(100m));
        invoice.Confirm(Confirmation, Money.Zero);

        Assert.Throws<CommerceDomainException>(() => invoice.RemoveLine(line.Id));
        Assert.Throws<CommerceDomainException>(() => invoice.ChangeUnitPrice(line.Id, new Money(200m)));
        Assert.Throws<CommerceDomainException>(() => invoice.SelectTaxRate(new InvoiceTaxRate(10m)));
        Assert.Throws<CommerceDomainException>(() => invoice.ChangeParty(NamedParty()));
        Assert.Throws<CommerceDomainException>(() => invoice.CancelDraft());
        Assert.Throws<CommerceDomainException>(() => invoice.RecordCancellation(new InvoiceAdjustmentId(invoice.Id.Value)));

        var reversal = new InvoiceAdjustmentId(Guid.NewGuid());
        invoice.RecordCancellation(reversal);
        Assert.Equal(InvoiceStatus.Cancelled, invoice.Status);
        Assert.Equal(reversal, invoice.AdjustmentId);
        Assert.Equal(itemId, Assert.Single(invoice.Lines).CatalogItemId);
        Assert.Equal("ادکلن قدیمی", line.ItemTitleSnapshot);
        Assert.Equal("عدد", line.UnitTitleSnapshot);
        Assert.Equal(new Money(100m), line.UnitPrice);
    }

    [Fact]
    public void DeliveryAndFullReturnFollowConfirmationInOrder()
    {
        var invoice = Invoice.DraftSale(NamedParty());
        var returnDocument = new InvoiceAdjustmentId(Guid.NewGuid());
        Assert.Throws<CommerceDomainException>(() => invoice.MarkDelivered(Confirmation));
        Assert.Throws<CommerceDomainException>(() => invoice.Confirm(Confirmation, Money.Zero));

        invoice.AddLine(NewItem(), "ادکلن", "عدد", 1m, new Money(100m));
        invoice.Confirm(Confirmation, Money.Zero);
        Assert.Throws<CommerceDomainException>(() => invoice.MarkDelivered(Confirmation.AddMinutes(-1)));
        Assert.Throws<CommerceDomainException>(() => invoice.RecordFullReturn(returnDocument));

        var delivery = Confirmation.AddMinutes(1);
        invoice.MarkDelivered(delivery);
        Assert.Throws<CommerceDomainException>(() => invoice.RecordCancellation(returnDocument));
        invoice.RecordFullReturn(returnDocument);

        Assert.Equal(InvoiceStatus.Returned, invoice.Status);
        Assert.Equal(returnDocument, invoice.AdjustmentId);
        Assert.Equal(delivery, invoice.DeliveredOn);
        Assert.Equal(new Money(100m), invoice.TotalPayable);
    }

    [Fact]
    public void InvalidAmountsAndMissingCatalogIdentityAreRejected()
    {
        var invoice = Invoice.DraftSale(NamedParty());

        Assert.Throws<CommerceDomainException>(() => invoice.AddLine(default, "بطری", "عدد", 1m, Money.Zero));
        Assert.Throws<CommerceDomainException>(() => invoice.AddLine(NewItem(), "بطری", "عدد", 0m, Money.Zero));
        Assert.Throws<CommerceDomainException>(() => invoice.AddLine(NewItem(), "بطری", "عدد", 1m, new Money(-1m)));
        Assert.Throws<CommerceDomainException>(() => Discount.Percent(101m));
        Assert.Throws<CommerceDomainException>(() => new InvoiceTaxRate(-1m));
        Assert.Empty(invoice.Lines);
    }

    private static CatalogItemId NewItem() => new(Guid.NewGuid());

    private static InvoiceParty NamedParty() => InvoiceParty.Named(PartyId.New(), "طرف‌حساب فروشگاه");
}
