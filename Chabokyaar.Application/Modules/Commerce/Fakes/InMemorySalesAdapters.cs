using System.Collections.Immutable;
using Chabokyaar.Application.Modules.Catalog.Ports;
using Chabokyaar.Application.Modules.Commerce.DTOs;
using Chabokyaar.Application.Modules.Commerce.Ports;
using Chabokyaar.Application.Modules.Commerce.Services;
using Chabokyaar.Application.Modules.Inventory.Ports;
using Core.Accounting.Entities;
using Core.Accounting.Services;
using Core.Catalog.ValueObjects;

namespace Chabokyaar.Application.Modules.Commerce.Fakes;

public sealed class InMemoryCommerceSettingsReader(IInventoryRepository inventoryRepository) : ICommerceSettingsReader
{
    public async Task<CommerceSettingsSnapshot> ReadAsync(CancellationToken cancellationToken)
    {
        var inventory = await inventoryRepository.ReadAsync(cancellationToken);
        return new CommerceSettingsSnapshot(
            DefaultProfitMarginPercent: 25m,
            CategoryProfitMargins: new Dictionary<Guid, decimal>(),
            DefaultSaleWarehouseId: inventory.Defaults.GeneralId,
            DefaultPurchaseWarehouseId: inventory.Defaults.PurchaseId);
    }
}

public sealed class InMemoryTaxRateRepository : ITaxRateRepository
{
    private static readonly IReadOnlyList<TaxRateOptionDto> Rates =
    [
        new(Guid.Parse("90000000-0000-0000-0000-000000000001"), "معاف از مالیات (۰٪)", 0m, true),
        new(Guid.Parse("90000000-0000-0000-0000-000000000002"), "مالیات بر ارزش افزوده (۱۰٪)", 10m, false),
        new(Guid.Parse("90000000-0000-0000-0000-000000000003"), "نرخ ویژه لوکس (۱۲٪)", 12m, false)
    ];

    public Task<IReadOnlyList<TaxRateOptionDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Rates);
    }

    public Task<TaxRateOptionDto?> FindByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Rates.FirstOrDefault(r => r.Id == id));
    }
}

public sealed class InMemorySalesCustomerRepository : ISalesCustomerRepository
{
    private readonly object _gate = new();
    private readonly List<SalesCustomerCardDto> _customers =
    [
        new(Guid.Parse("10000000-0000-0000-0000-000000000000"), "مشتری رهگذر", null, 0m, true),
        new(Guid.Parse("10000000-0000-0000-0000-000000000001"), "مریم احمدی", "09121112233", -1_800_000m, false),
        new(Guid.Parse("10000000-0000-0000-0000-000000000002"), "امیر رضایی", "09123334455", 0m, false),
        new(Guid.Parse("10000000-0000-0000-0000-000000000003"), "نازنین محمدی", "09357778899", 12_000_000m, false),
        new(Guid.Parse("10000000-0000-0000-0000-000000000004"), "رضا کریمی", "09198887766", -4_500_000m, false),
        new(Guid.Parse("10000000-0000-0000-0000-000000000005"), "سارا حسینی", "09102223344", 0m, false),
        new(Guid.Parse("10000000-0000-0000-0000-000000000006"), "پویا مرادی", "09124445566", 3_200_000m, false),
        new(Guid.Parse("10000000-0000-0000-0000-000000000007"), "الهام کاظمی", "09369990011", 0m, false),
        new(Guid.Parse("10000000-0000-0000-0000-000000000008"), "مهرداد شریفی", "09126667788", -950_000m, false)
    ];

    public Task<IReadOnlyList<SalesCustomerCardDto>> SearchAsync(string? searchTerm, int limit, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var term = SalesPricingHelper.NormalizePersian(searchTerm);
        lock (_gate)
        {
            var results = _customers
                .Where(c => string.IsNullOrEmpty(term)
                    || SalesPricingHelper.NormalizePersian(c.FullName).Contains(term, StringComparison.OrdinalIgnoreCase)
                    || (c.PhoneNumber?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false))
                .Take(Math.Max(1, limit))
                .ToList();
            return Task.FromResult<IReadOnlyList<SalesCustomerCardDto>>(results);
        }
    }

    public Task<SalesCustomerCardDto?> FindByIdAsync(Guid partyId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
            return Task.FromResult(_customers.FirstOrDefault(c => c.PartyId == partyId));
    }

    public Task<SalesCustomerCardDto> AddAsync(string fullName, string? phoneNumber, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            var created = new SalesCustomerCardDto(Guid.NewGuid(), fullName, phoneNumber, 0m, false);
            _customers.Add(created);
            return Task.FromResult(created);
        }
    }

    public Task UpdateBalanceAsync(Guid partyId, decimal deltaRials, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            var idx = _customers.FindIndex(c => c.PartyId == partyId);
            if (idx >= 0)
            {
                var current = _customers[idx];
                _customers[idx] = current with { AccountBalanceRials = current.AccountBalanceRials + deltaRials };
            }
        }
        return Task.CompletedTask;
    }
}

public sealed class InMemoryAiFormulaCatalogReader(
    ICatalogRepository catalogRepository,
    Chabokyaar.Application.Modules.AiFragrance.Fakes.InMemoryAiFragranceFormulaSyncBridge? formulaSyncBridge = null) : IAiFormulaCatalogReader
{
    public async Task<IReadOnlyList<AiFormulaDefinition>> GetAllAsync(CancellationToken cancellationToken)
    {
        var catalog = await catalogRepository.ReadAsync(cancellationToken);
        var essences = catalog.Items.Where(i => i.IsActive && i.Specification.Kind == CatalogItemKind.Essence).ToList();
        var results = new List<AiFormulaDefinition>();

        if (essences.Count > 0)
        {
            var first = essences[0];
            var second = essences.Count > 1 ? essences[1] : essences[0];
            var third = essences.Count > 2 ? essences[2] : essences[0];
            var fourth = essences.Count > 3 ? essences[3] : second;
            var fifth = essences.Count > 4 ? essences[4] : third;
            results.AddRange(
            [
                new AiFormulaDefinition(
                    Guid.Parse("80000000-0000-0000-0000-000000000001"),
                    "ترکیب خنک و چوبی روزانه (هوش مصنوعی)",
                    "مناسب استفادهٔ چهارفصل با پخش بوی متعادل",
                    [(first.Id, first.Specification.EssenceQuality ?? "ممتاز", 60m), (second.Id, second.Specification.EssenceQuality ?? "ممتاز", 40m)]),
                new AiFormulaDefinition(
                    Guid.Parse("80000000-0000-0000-0000-000000000002"),
                    "ترکیب غلیظ و مجلسی شبانه (هوش مصنوعی)",
                    "رایحهٔ عمیق و لوکس با ماندگاری طولانی",
                    [(fourth.Id, fourth.Specification.EssenceQuality ?? "ممتاز", 55m), (fifth.Id, fifth.Specification.EssenceQuality ?? "ممتاز", 45m)]),
                new AiFormulaDefinition(
                    Guid.Parse("80000000-0000-0000-0000-000000000003"),
                    "ترکیب سه‌گانهٔ مدرن و اسپرت (هوش مصنوعی)",
                    "بالانس مرکبات، چوب و نت دریایی برای مصرف روزمره",
                    [(first.Id, first.Specification.EssenceQuality ?? "ممتاز", 45m), (third.Id, third.Specification.EssenceQuality ?? "ممتاز", 35m), (second.Id, second.Specification.EssenceQuality ?? "ممتاز", 20m)]),
                new AiFormulaDefinition(
                    Guid.Parse("80000000-0000-0000-0000-000000000004"),
                    "امضای خاص چوب و زعفران (هوش مصنوعی)",
                    "پیشنهاد ویژهٔ فصل پاییز و زمستان",
                    [(fifth.Id, fifth.Specification.EssenceQuality ?? "ممتاز", 65m), (first.Id, first.Specification.EssenceQuality ?? "ممتاز", 35m)])
            ]);
        }

        if (formulaSyncBridge is not null)
        {
            foreach (var synced in formulaSyncBridge.GetSyncedDefinitions())
            {
                if (synced.Ingredients.Count > 0 && results.All(r => r.Id != synced.Id))
                {
                    results.Add(synced);
                }
            }
        }

        return results;
    }
}

public sealed class InMemorySalesDraftRepository : ISalesDraftRepository
{
    private readonly object _gate = new();
    private SalesDraftDto? _latest;

    public Task SaveAsync(SalesDraftDto draft, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
            _latest = draft;
        return Task.CompletedTask;
    }

    public Task<SalesDraftDto?> GetLatestAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
            return Task.FromResult(_latest);
    }
}

public sealed class InMemoryCommerceAccountingPort : ICommerceAccountingPort
{
    private readonly object _gate = new();
    private readonly List<JournalEntry> _entries = [];
    private readonly FiscalYear _fiscalYear = FiscalYear.Create("سال مالی ۱۴۰۵", new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31));
    private readonly AutoPostingMapper _mapper = new();

    public IReadOnlyList<JournalEntry> Entries
    {
        get { lock (_gate) return _entries.ToList(); }
    }

    public Task<Guid> PostAutoEntryAsync(AutoPostingRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var entry = _mapper.Build(request, _fiscalYear);
        entry.Post(_fiscalYear);
        lock (_gate)
            _entries.Add(entry);
        return Task.FromResult(entry.Id);
    }
}
