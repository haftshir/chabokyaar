using Core.Commerce.Exceptions;
using Core.Commerce.ValueObjects;
using Core.SharedKernel;

namespace Core.Commerce.Entities;

public enum ReturnScope { Full, Partial }

public enum ReturnLineDisposition
{
    RestockToInventory,
    RecordAsWaste,
    ConvertToShowcaseReadyProduct
}

public enum ReturnSettlementMode
{
    ImmediateRefund,
    AdjustPartyBalance,
    ChequeReversalOrOffset
}

public sealed record ReturnLineRequest(
    Guid SourceLineId,
    decimal ReturnedQuantity,
    ReturnLineDisposition Disposition,
    bool IsFragranceBlend = false);

public sealed record InvoiceReturnLine
{
    internal InvoiceReturnLine(
        Guid sourceLineId,
        CatalogItemId catalogItemId,
        string itemTitleSnapshot,
        string unitTitleSnapshot,
        decimal originalQuantity,
        decimal returnedQuantity,
        Money grossLineRefund,
        Money proRataDiscountShare,
        Money proRataTaxShare,
        ReturnLineDisposition disposition,
        bool isFragranceBlend)
    {
        SourceLineId = sourceLineId;
        CatalogItemId = catalogItemId;
        ItemTitleSnapshot = itemTitleSnapshot;
        UnitTitleSnapshot = unitTitleSnapshot;
        OriginalQuantity = originalQuantity;
        ReturnedQuantity = returnedQuantity;
        GrossLineRefund = grossLineRefund;
        ProRataDiscountShare = proRataDiscountShare;
        ProRataTaxShare = proRataTaxShare;
        Disposition = disposition;
        IsFragranceBlend = isFragranceBlend;
    }

    public Guid SourceLineId { get; }
    public CatalogItemId CatalogItemId { get; }
    public string ItemTitleSnapshot { get; }
    public string UnitTitleSnapshot { get; }
    public decimal OriginalQuantity { get; }
    public decimal ReturnedQuantity { get; }
    public Money GrossLineRefund { get; }
    public Money ProRataDiscountShare { get; }
    public Money ProRataTaxShare { get; }
    public Money NetRefundAmount => GrossLineRefund + ProRataTaxShare - ProRataDiscountShare;
    public ReturnLineDisposition Disposition { get; }
    public bool IsFragranceBlend { get; }

    internal InvoiceReturnLine WithAdjustedTaxShare(Money adjustment) =>
        new(
            SourceLineId,
            CatalogItemId,
            ItemTitleSnapshot,
            UnitTitleSnapshot,
            OriginalQuantity,
            ReturnedQuantity,
            GrossLineRefund,
            ProRataDiscountShare,
            ProRataTaxShare + adjustment,
            Disposition,
            IsFragranceBlend);
}

public sealed class InvoiceReturn : AggregateRoot<InvoiceAdjustmentId>
{
    private readonly List<InvoiceReturnLine> _lines;

    private InvoiceReturn(
        InvoiceAdjustmentId id,
        InvoiceId sourceInvoiceId,
        InvoiceKind sourceKind,
        InvoiceParty party,
        ReturnScope scope,
        List<InvoiceReturnLine> lines,
        ReturnSettlementMode settlementMode,
        Money cashOrBankRefunded,
        DateTimeOffset returnedOn) : base(id)
    {
        SourceInvoiceId = sourceInvoiceId;
        SourceKind = sourceKind;
        Party = party;
        Scope = scope;
        _lines = lines;
        SettlementMode = settlementMode;
        TotalNetRefund = Money.FromRials(lines.Sum(l => l.NetRefundAmount.Rials));
        CashOrBankRefunded = cashOrBankRefunded;
        BalanceAdjustmentAmount = TotalNetRefund - cashOrBankRefunded;
        ReturnedOn = returnedOn;
    }

    public InvoiceId SourceInvoiceId { get; }
    public InvoiceKind SourceKind { get; }
    public InvoiceParty Party { get; }
    public ReturnScope Scope { get; }
    public IReadOnlyList<InvoiceReturnLine> Lines => _lines.AsReadOnly();
    public ReturnSettlementMode SettlementMode { get; }
    public Money TotalNetRefund { get; }
    public Money CashOrBankRefunded { get; }
    public Money BalanceAdjustmentAmount { get; }
    public DateTimeOffset ReturnedOn { get; }

    public static InvoiceReturn Create(
        Invoice sourceInvoice,
        ReturnScope scope,
        IReadOnlyList<ReturnLineRequest> requests,
        ReturnSettlementMode settlementMode,
        Money cashOrBankRefunded,
        DateTimeOffset returnedOn)
    {
        ArgumentNullException.ThrowIfNull(sourceInvoice);
        ArgumentNullException.ThrowIfNull(requests);

        if (sourceInvoice.Status != InvoiceStatus.Delivered)
            throw new CommerceDomainException("مرجوعی فقط برای فاکتور تحویل‌شده قابل ثبت است.");

        if (requests.Count == 0)
            throw new CommerceDomainException("حداقل یک ردیف برای مرجوعی باید انتخاب شود.");

        if (returnedOn < sourceInvoice.DeliveredOn)
            throw new CommerceDomainException("تاریخ مرجوعی نمی‌تواند پیش از تاریخ تحویل فاکتور باشد.");

        if (sourceInvoice.Kind == InvoiceKind.Sale &&
            sourceInvoice.Party.IsWalkIn &&
            settlementMode != ReturnSettlementMode.ImmediateRefund)
        {
            throw new CommerceDomainException("در مرجوعی فروش برای مشتری رهگذر، بازپرداخت فوری وجه الزامی است.");
        }

        if (requests.Select(r => r.SourceLineId).Distinct().Count() != requests.Count)
            throw new CommerceDomainException("ردیف تکراری در درخواست مرجوعی مجاز نیست.");

        var returnLines = BuildReturnLines(sourceInvoice, scope, requests);
        var totalNetRefund = Money.FromRials(returnLines.Sum(l => l.NetRefundAmount.Rials));

        if (cashOrBankRefunded.Rials < 0m || cashOrBankRefunded.Rials > totalNetRefund.Rials)
            throw new CommerceDomainException("مبلغ وجه مستردشده باید بین صفر و جمع خالص مرجوعی باشد.");

        if (settlementMode == ReturnSettlementMode.ImmediateRefund && cashOrBankRefunded != totalNetRefund)
            throw new CommerceDomainException("در تسویهٔ فوری مرجوعی، کل مبلغ خالص باید به صورت نقدی یا بانکی پرداخت/دریافت شود.");

        return new InvoiceReturn(
            new InvoiceAdjustmentId(Guid.NewGuid()),
            sourceInvoice.Id,
            sourceInvoice.Kind,
            sourceInvoice.Party,
            scope,
            returnLines,
            settlementMode,
            cashOrBankRefunded,
            returnedOn);
    }

    private static List<InvoiceReturnLine> BuildReturnLines(
        Invoice sourceInvoice,
        ReturnScope scope,
        IReadOnlyList<ReturnLineRequest> requests)
    {
        if (scope == ReturnScope.Full && requests.Count != sourceInvoice.Lines.Count)
            throw new CommerceDomainException("در مرجوعی کامل باید تمام ردیف‌های فاکتور با مقدار کامل انتخاب شوند.");

        var linesById = sourceInvoice.Lines.ToDictionary(l => l.Id);
        var subtotalRials = sourceInvoice.Subtotal.Rials;
        var result = new List<InvoiceReturnLine>(requests.Count);

        foreach (var req in requests)
        {
            if (!linesById.TryGetValue(req.SourceLineId, out var sourceLine))
                throw new CommerceDomainException("ردیف انتخاب‌شده در فاکتور مبدأ وجود ندارد.");

            if (req.ReturnedQuantity <= 0m || req.ReturnedQuantity > sourceLine.Quantity)
                throw new CommerceDomainException("مقدار مرجوعی باید بزرگ‌تر از صفر و حداکثر برابر مقدار فاکتور باشد.");

            if (scope == ReturnScope.Full && req.ReturnedQuantity != sourceLine.Quantity)
                throw new CommerceDomainException("در مرجوعی کامل، مقدار هر ردیف باید برابر مقدار کامل فاکتور باشد.");

            ValidateDisposition(sourceInvoice.Kind, req);

            var grossRials = sourceLine.UnitPrice.Rials * req.ReturnedQuantity;
            var ratio = subtotalRials > 0m ? grossRials / subtotalRials : 0m;
            var taxShare = sourceInvoice.TaxAmount * ratio;
            var discountShare = sourceInvoice.DiscountAmount * ratio;

            result.Add(new InvoiceReturnLine(
                sourceLine.Id,
                sourceLine.CatalogItemId,
                sourceLine.ItemTitleSnapshot,
                sourceLine.UnitTitleSnapshot,
                sourceLine.Quantity,
                req.ReturnedQuantity,
                Money.FromRials(grossRials),
                discountShare,
                taxShare,
                req.Disposition,
                req.IsFragranceBlend));
        }

        if (scope == ReturnScope.Full && result.Count > 0)
        {
            var sumNet = result.Sum(l => l.NetRefundAmount.Rials);
            var diff = sourceInvoice.TotalPayable.Rials - sumNet;
            if (diff != 0m)
                result[^1] = result[^1].WithAdjustedTaxShare(Money.FromRials(diff));
        }

        return result;
    }

    private static void ValidateDisposition(InvoiceKind sourceKind, ReturnLineRequest req)
    {
        if (req.IsFragranceBlend && req.Disposition == ReturnLineDisposition.RestockToInventory)
            throw new CommerceDomainException("عطر گرمی یا ترکیبی مرجوعی به موجودی اسانس/فیکساتور برنمی‌گردد و باید به‌عنوان قلم آمادهٔ ویترین یا ضایعات ثبت شود.");

        if (!req.IsFragranceBlend && req.Disposition == ReturnLineDisposition.ConvertToShowcaseReadyProduct)
            throw new CommerceDomainException("تبدیل به قلم آمادهٔ ویترین فقط برای عطر گرمی یا ترکیبی مجاز است.");

        if (sourceKind == InvoiceKind.Purchase && req.Disposition == ReturnLineDisposition.ConvertToShowcaseReadyProduct)
            throw new CommerceDomainException("تبدیل به قلم آمادهٔ ویترین در مرجوعی خرید مجاز نیست.");
    }
}
