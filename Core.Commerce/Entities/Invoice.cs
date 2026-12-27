using Core.Commerce.Exceptions;
using Core.Commerce.ValueObjects;
using Core.SharedKernel;

namespace Core.Commerce.Entities;

public enum InvoiceKind { Sale, Purchase }

public enum InvoiceStatus { Draft, Confirmed, Delivered, Cancelled, Returned }

public sealed class Invoice : AggregateRoot<InvoiceId>
{
    private List<InvoiceLine> _lines = [];
    private readonly List<InvoiceAdjustmentId> _partialReturnIds = [];

    private Invoice(InvoiceKind kind, InvoiceParty party) : base(InvoiceId.New())
    {
        Kind = kind;
        Party = ValidateParty(party);
    }

    public InvoiceKind Kind { get; }
    public InvoiceStatus Status { get; private set; } = InvoiceStatus.Draft;
    public InvoiceParty Party { get; private set; }
    public IReadOnlyList<InvoiceLine> Lines => _lines.AsReadOnly();
    public Discount Discount { get; private set; } = Discount.None;
    public InvoiceTaxRate TaxRate { get; private set; } = InvoiceTaxRate.None;
    public Money Subtotal { get; private set; }
    public Money DiscountAmount { get; private set; }
    public Money TaxAmount { get; private set; }
    public Money TotalPayable { get; private set; }
    public Money CreditAtConfirmation { get; private set; }
    public PurchaseSettlement? PurchaseSettlement { get; private set; }
    public DateTimeOffset? ConfirmedOn { get; private set; }
    public DateTimeOffset? DeliveredOn { get; private set; }
    public InvoiceAdjustmentId? AdjustmentId { get; private set; }
    public IReadOnlyList<InvoiceAdjustmentId> PartialReturnIds => _partialReturnIds.AsReadOnly();

    public static Invoice DraftSale(InvoiceParty buyer) => new(InvoiceKind.Sale, buyer);

    public static Invoice DraftPurchase(InvoiceParty supplier) => new(InvoiceKind.Purchase, supplier);

    public void ChangeParty(InvoiceParty party)
    {
        EnsureDraft();
        Party = ValidateParty(party);
    }

    public InvoiceLine AddLine(
        CatalogItemId catalogItemId, string itemTitle, string unitTitle, decimal quantity, Money unitPrice)
    {
        EnsureDraft();
        var line = InvoiceLine.Create(catalogItemId, itemTitle, unitTitle, quantity, unitPrice);
        ApplyDraft([.. _lines, line], Discount, TaxRate);
        return line;
    }

    public InvoiceLine AddPurchaseLine(
        CatalogItemId catalogItemId,
        string itemTitle,
        string unitTitle,
        decimal quantity,
        Money unitPurchasePrice,
        Money? optionalReplacementPrice = null)
    {
        if (Kind != InvoiceKind.Purchase)
            throw new CommerceDomainException("افزودن ردیف خرید با قیمت جایگزینی فقط برای فاکتور خرید مجاز است.");

        EnsureDraft();
        var line = InvoiceLine.Create(
            catalogItemId, itemTitle, unitTitle, quantity, unitPurchasePrice, optionalReplacementPrice);
        ApplyDraft([.. _lines, line], Discount, TaxRate);
        return line;
    }

    public void RemoveLine(Guid lineId)
    {
        EnsureDraft();
        var updated = new List<InvoiceLine>(_lines);
        updated.RemoveAt(FindLineIndex(lineId));
        ApplyDraft(updated, Discount, TaxRate);
    }

    public void ChangeUnitPrice(Guid lineId, Money unitPrice) =>
        ReplaceLine(lineId, line => line.WithUnitPrice(unitPrice));

    public void ChangeLineTotal(Guid lineId, Money total) =>
        ReplaceLine(lineId, line => line.WithTotal(total));

    public void SetDiscount(Discount discount)
    {
        EnsureDraft();
        ArgumentNullException.ThrowIfNull(discount);
        ApplyDraft(_lines, discount, TaxRate);
    }

    public void SelectTaxRate(InvoiceTaxRate taxRate)
    {
        EnsureDraft();
        ArgumentNullException.ThrowIfNull(taxRate);
        ApplyDraft(_lines, Discount, taxRate);
    }

    public void Confirm(DateTimeOffset confirmedOn, Money creditAmount)
    {
        EnsureDraft();
        if (_lines.Count == 0)
            throw new CommerceDomainException("فاکتور بدون ردیف قابل نهایی‌کردن نیست.");

        if (creditAmount.Rials < 0m || creditAmount.Rials > TotalPayable.Rials)
            throw new CommerceDomainException("مبلغ نسیه باید بین صفر و مبلغ قابل پرداخت باشد.");

        if (Party.IsWalkIn && creditAmount.Rials > 0m)
            throw new CommerceDomainException("برای فروش نسیه باید طرف‌حساب مشخص انتخاب شود.");

        CreditAtConfirmation = creditAmount;
        ConfirmedOn = confirmedOn;
        Status = InvoiceStatus.Confirmed;
    }

    public void ConfirmPurchase(DateTimeOffset confirmedOn, PurchaseSettlement settlement)
    {
        if (Kind != InvoiceKind.Purchase)
            throw new CommerceDomainException("تسویهٔ خرید فقط برای فاکتور خرید قابل ثبت است.");

        EnsureDraft();
        ArgumentNullException.ThrowIfNull(settlement);
        if (_lines.Count == 0)
            throw new CommerceDomainException("فاکتور بدون ردیف قابل نهایی‌کردن نیست.");

        if (settlement.TotalPayable != TotalPayable)
            throw new CommerceDomainException("مبلغ قابل پرداخت در تسویه با جمع کل فاکتور خرید مطابقت ندارد.");

        PurchaseSettlement = settlement;
        CreditAtConfirmation = settlement.CreditRemaining;
        ConfirmedOn = confirmedOn;
        Status = InvoiceStatus.Confirmed;
    }

    public void MarkDelivered(DateTimeOffset deliveredOn)
    {
        if (Status != InvoiceStatus.Confirmed || deliveredOn < ConfirmedOn)
            throw new CommerceDomainException("تحویل فقط پس از نهایی‌شدن فاکتور قابل ثبت است.");

        DeliveredOn = deliveredOn;
        Status = InvoiceStatus.Delivered;
    }

    public void CancelDraft()
    {
        EnsureDraft();
        Status = InvoiceStatus.Cancelled;
    }

    public void RecordCancellation(InvoiceAdjustmentId reversalId)
    {
        if (Status != InvoiceStatus.Confirmed)
            throw new CommerceDomainException("ابطال سند قطعی فقط برای فاکتور تحویل‌نشده مجاز است.");

        RecordAdjustment(reversalId, InvoiceStatus.Cancelled);
    }

    public void RecordFullReturn(InvoiceAdjustmentId returnDocumentId)
    {
        if (Status != InvoiceStatus.Delivered)
            throw new CommerceDomainException("مرجوعی کامل فقط برای فاکتور تحویل‌شده قابل ثبت است.");

        RecordAdjustment(returnDocumentId, InvoiceStatus.Returned);
    }

    public void RecordPartialReturn(InvoiceAdjustmentId returnDocumentId)
    {
        if (Status != InvoiceStatus.Delivered)
            throw new CommerceDomainException("مرجوعی جزئی فقط برای فاکتور تحویل‌شده قابل ثبت است.");

        if (returnDocumentId.Value == Guid.Empty || returnDocumentId.Value == Id.Value || _partialReturnIds.Contains(returnDocumentId))
            throw new CommerceDomainException("شناسهٔ سند مرجوعی جزئی مستقل و غیرتکراری الزامی است.");

        _partialReturnIds.Add(returnDocumentId);
    }

    private void RecordAdjustment(InvoiceAdjustmentId adjustmentId, InvoiceStatus status)
    {
        if (adjustmentId.Value == Guid.Empty || adjustmentId.Value == Id.Value)
            throw new CommerceDomainException("شناسهٔ سند اصلاحی مستقل الزامی است.");

        AdjustmentId = adjustmentId;
        Status = status;
    }

    private InvoiceParty ValidateParty(InvoiceParty party)
    {
        ArgumentNullException.ThrowIfNull(party);
        if (Kind == InvoiceKind.Purchase && party.IsWalkIn)
            throw new CommerceDomainException("برای فاکتور خرید باید تأمین‌کنندهٔ مشخص انتخاب شود.");

        return party;
    }

    private int FindLineIndex(Guid lineId)
    {
        var index = _lines.FindIndex(line => line.Id == lineId);
        if (index < 0)
            throw new CommerceDomainException("ردیف فاکتور پیدا نشد.");

        return index;
    }

    private void ReplaceLine(Guid lineId, Func<InvoiceLine, InvoiceLine> replace)
    {
        EnsureDraft();
        var index = FindLineIndex(lineId);
        var updated = new List<InvoiceLine>(_lines);
        updated[index] = replace(updated[index]);
        ApplyDraft(updated, Discount, TaxRate);
    }

    private void ApplyDraft(List<InvoiceLine> lines, Discount discount, InvoiceTaxRate taxRate)
    {
        var subtotal = Money.FromRials(lines.Sum(line => line.Total.Rials));
        var taxAmount = subtotal * (taxRate.Percentage / 100m);
        var grossTotal = subtotal + taxAmount;
        var discountAmount = discount.Calculate(grossTotal);
        var total = grossTotal - discountAmount;

        _lines = lines;
        Discount = discount;
        TaxRate = taxRate;
        Subtotal = subtotal;
        DiscountAmount = discountAmount;
        TaxAmount = taxAmount;
        TotalPayable = total;
    }

    private void EnsureDraft()
    {
        if (Status != InvoiceStatus.Draft)
            throw new CommerceDomainException("فقط پیش‌نویس فاکتور قابل ویرایش است.");
    }
}
