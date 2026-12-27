using Chabokyaar.Application.Modules.Commerce.DTOs;
using Chabokyaar.Application.Modules.Commerce.Ports;
using Core.Commerce.Entities;
using Core.Commerce.ValueObjects;
using Core.SharedKernel;
using Core.SharedKernel.Ids;

namespace Chabokyaar.Application.Modules.Commerce.Fakes;

public sealed class InMemoryPurchaseSupplierRepository : IPurchaseSupplierRepository
{
    private readonly Lock _gate = new();
    private readonly List<PurchaseSupplierCardDto> _suppliers =
    [
        new(new Guid("a1111111-0000-0000-0000-000000000001"), "پخش عطر آریا", "09123456789", 12_000_000m),
        new(new Guid("a1111111-0000-0000-0000-000000000002"), "شرکت شیشه و ملزومات پارس", "02155667788", 0m),
        new(new Guid("a1111111-0000-0000-0000-000000000003"), "گالری رایحه شرق", "09128889900", 2_500_000m)
    ];

    public Task<IReadOnlyList<PurchaseSupplierCardDto>> SearchAsync(
        string? searchTerm,
        int limit,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var term = NormalizePersian(searchTerm);
        lock (_gate)
        {
            IEnumerable<PurchaseSupplierCardDto> query = _suppliers;
            if (!string.IsNullOrWhiteSpace(term))
            {
                query = query.Where(s =>
                    NormalizePersian(s.FullName).Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    (s.PhoneNumber?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false));
            }

            return Task.FromResult<IReadOnlyList<PurchaseSupplierCardDto>>(
                query.Take(Math.Max(1, limit)).ToList());
        }
    }

    public Task<PurchaseSupplierCardDto?> FindByIdAsync(Guid partyId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            return Task.FromResult(_suppliers.FirstOrDefault(s => s.PartyId == partyId));
        }
    }

    public Task<PurchaseSupplierCardDto> AddAsync(
        string fullName,
        string phoneNumber,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var created = new PurchaseSupplierCardDto(
            Guid.NewGuid(),
            fullName.Trim(),
            phoneNumber.Trim(),
            0m);

        lock (_gate)
        {
            _suppliers.Add(created);
        }

        return Task.FromResult(created);
    }

    public Task UpdateDebtAsync(Guid partyId, decimal deltaDebtRials, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            var idx = _suppliers.FindIndex(s => s.PartyId == partyId);
            if (idx >= 0)
            {
                var current = _suppliers[idx];
                _suppliers[idx] = current with { PreviousDebtRials = current.PreviousDebtRials + deltaDebtRials };
            }
        }

        return Task.CompletedTask;
    }

    private static string NormalizePersian(string? input) =>
        (input ?? string.Empty).Trim().Replace('ي', 'ی').Replace('ك', 'ک');
}

public sealed class InMemoryPurchaseDraftRepository : IPurchaseDraftRepository
{
    private readonly Lock _gate = new();
    private PurchaseDraftDto? _latest;

    public Task SaveAsync(PurchaseDraftDto draft, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            _latest = draft;
        }

        return Task.CompletedTask;
    }

    public Task<PurchaseDraftDto?> GetLatestAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            return Task.FromResult(_latest);
        }
    }
}

public sealed class InMemoryCommerceInvoiceStore : ICommerceInvoiceStore
{
    private readonly Lock _gate = new();
    private readonly Dictionary<Guid, StoredCommerceInvoice> _invoices = new();
    private readonly List<InvoiceReturn> _returns = [];

    public InMemoryCommerceInvoiceStore()
    {
        SeedSampleInvoices();
    }

    public Task<StoredCommerceInvoice?> FindByIdAsync(Guid invoiceId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            return Task.FromResult(_invoices.GetValueOrDefault(invoiceId));
        }
    }

    public Task SaveAsync(StoredCommerceInvoice storedInvoice, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            _invoices[storedInvoice.Invoice.Id.Value] = storedInvoice;
        }

        return Task.CompletedTask;
    }

    public Task RecordReturnAsync(Guid invoiceId, InvoiceReturn returnDocument, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            if (_invoices.TryGetValue(invoiceId, out var existing))
            {
                var updatedCounts = new Dictionary<Guid, decimal>(existing.ReturnedQuantitiesByLine);
                foreach (var line in returnDocument.Lines)
                {
                    updatedCounts[line.SourceLineId] =
                        updatedCounts.GetValueOrDefault(line.SourceLineId) + line.ReturnedQuantity;
                }

                _invoices[invoiceId] = existing with { ReturnedQuantitiesByLine = updatedCounts };
            }

            _returns.Add(returnDocument);
        }

        return Task.CompletedTask;
    }

    private void SeedSampleInvoices()
    {
        var now = new DateTimeOffset(2026, 12, 24, 10, 0, 0, TimeSpan.Zero);

        // ۱. فاکتور فروش تحویل‌شده برای تست مرجوعی جزئی/کامل (شامل عطر ترکیبی + قلم عددی + مالیات و تخفیف)
        var saleParty = InvoiceParty.Named(new PartyId(new Guid("00000002-0000-0002-0000-000000000000")), "امیر رضایی");
        var saleInvoice = Invoice.DraftSale(saleParty);
        var blendLine = saleInvoice.AddLine(
            new CatalogItemId(new Guid("c1111111-0000-0000-0000-000000000001")),
            "عطر دست‌ساز اونتوس ۵۰میل",
            "عدد",
            1m,
            Money.FromRials(5_000_000m));
        var deodorantLine = saleInvoice.AddLine(
            new CatalogItemId(new Guid("c1111111-0000-0000-0000-000000000002")),
            "مام رول نیوآ ۵۰میل",
            "عدد",
            2m,
            Money.FromRials(700_000m));
        saleInvoice.SelectTaxRate(new InvoiceTaxRate(10m));
        saleInvoice.SetDiscount(Discount.Fixed(Money.FromRials(640_000m)));
        saleInvoice.Confirm(now, Money.Zero);
        saleInvoice.MarkDelivered(now.AddMinutes(5));

        _invoices[saleInvoice.Id.Value] = new StoredCommerceInvoice(
            saleInvoice,
            "F-1405-0842",
            new DateOnly(2026, 12, 24),
            HasUnclearedCheque: false,
            FragranceBlendLineFlags: new Dictionary<Guid, bool>
            {
                [blendLine.Id] = true,
                [deodorantLine.Id] = false
            },
            ReturnedQuantitiesByLine: new Dictionary<Guid, decimal>());

        // ۲. فاکتور خرید تحویل‌شده برای تست مرجوعی خرید (همراه با چک پاس‌نشده)
        var purchaseParty = InvoiceParty.Named(new PartyId(new Guid("a1111111-0000-0000-0000-000000000001")), "پخش عطر آریا");
        var purchaseInvoice = Invoice.DraftPurchase(purchaseParty);
        var essenceLine = purchaseInvoice.AddPurchaseLine(
            new CatalogItemId(new Guid("c1111111-0000-0000-0000-000000000003")),
            "اسانس بلک افغان (کیفیت A+)",
            "گرم",
            50m,
            Money.FromRials(400_000m));
        purchaseInvoice.ConfirmPurchase(
            now.AddDays(-2),
            new PurchaseSettlement(
                purchaseInvoice.TotalPayable,
                Money.FromRials(10_000_000m),
                Money.FromRials(10_000_000m),
                Money.FromRials(12_000_000m)));
        purchaseInvoice.MarkDelivered(now.AddDays(-2).AddMinutes(5));

        _invoices[purchaseInvoice.Id.Value] = new StoredCommerceInvoice(
            purchaseInvoice,
            "P-1405-0094",
            new DateOnly(2026, 12, 20),
            HasUnclearedCheque: true,
            FragranceBlendLineFlags: new Dictionary<Guid, bool>
            {
                [essenceLine.Id] = false
            },
            ReturnedQuantitiesByLine: new Dictionary<Guid, decimal>());
    }
}
