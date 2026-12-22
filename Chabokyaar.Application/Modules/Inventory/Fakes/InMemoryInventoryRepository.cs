using Chabokyaar.Application.Modules.Inventory.DTOs;
using Chabokyaar.Application.Modules.Inventory.Ports;
using Core.Inventory.Enums;
using Chabokyaar.Application.Modules.Catalog.Ports;
using Chabokyaar.Application.Modules.Catalog.Services;
using Core.Catalog.Entities;
using Core.Catalog.Services;
using Core.Catalog.ValueObjects;
using Core.SharedKernel;

namespace Chabokyaar.Application.Modules.Inventory.Fakes;

public sealed record InMemoryInventoryOptions(bool RegisteredBusiness = false, bool CatalogAvailable = true);

public sealed class InMemoryInventoryRepository : IInventoryRepository
{
    private readonly object _gate = new();
    private InventoryState _state;

    public InMemoryInventoryRepository(InMemoryInventoryOptions options)
    {
        _state = InventoryState.Empty;
        if (!options.RegisteredBusiness)
            return;

        string[] names = ["انبار اصلی", "ویترین", "انبار شیشه‌ها", "انبار بسته‌بندی", "انبار شعبه"];
        var warehouses = names.Select((name, index) =>
            new WarehouseDto(Guid.NewGuid(), $"WH-{index + 1:0000}", name, null, index == 0)).ToArray();
        var main = warehouses[0];
        var fragrance = FragranceProfile.CreateManual("بهارنارنج", "عطرسرا");
        var perfume = FragranceProfile.CreateManual("چوب صندل", "عطرسرا");
        var product = ProductProfile.Create("بادی اسپلش", "عطرسرا", "وانیل");
        var categories = CatalogWorkflows.Categories;
        var catalog = CatalogState.Empty with { Fragrances = [fragrance, perfume], Products = [product] };
        (string Title, string Category, CatalogItemSpecification Specification, decimal Price)[] samples =
        [
            ("اسانس بهارنارنج", "عطر گرمی", CatalogItemSpecification.Essence(fragrance.Id, "ممتاز"), 140000),
            ("ادکلن چوب صندل", "ادکلن", CatalogItemSpecification.Perfume(perfume.Id, PerfumeEdition.Original, 50), 2700000),
            ("شیشه ۳۰ میلی‌لیتری", "شیشه", CatalogItemSpecification.Bottle(30), 320000),
            ("بادی اسپلش وانیل", "بادی اسپلش", CatalogItemSpecification.ProductVariant(product.Id, 200, "وانیل"), 1500000),
            ("فیکساتور", "فیکساتور", CatalogItemSpecification.Fixative("فیکساتور", "عطرسرا", "معمولی"), 100000)
        ];
        foreach (var sample in samples)
        {
            var category = categories.Categories.Single(item => item.Title == sample.Category);
            var item = CatalogItemPolicy.Create(sample.Title, category.Id, categories, sample.Specification, Money.FromRials(sample.Price), catalog.Items);
            catalog = catalog with { Items = catalog.Items.Add(item) };
        }
        var postings = catalog.Items.Select((item, index) =>
            new InventoryPosting(Guid.NewGuid(), item.Unit == CatalogUnit.Counted ? StockUnit.Counted : StockUnit.Weighed, StockOperation.Opening,
                new(item.Id, (index + 1) * 10, main.Id, UnitCostTomans: 10000 + index * 1000),
                new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero))).ToArray();
        var documents = postings.Select(posting => new StockDocumentDto(Guid.NewGuid(), posting.Operation,
            [posting.Line], [posting.Id], posting.PostedAt));
        _state = _state with
        {
            Catalog = catalog,
            Warehouses = _state.Warehouses.AddRange(warehouses.Select(item => KeyValuePair.Create(item.Id, item))),
            Defaults = new(main.Id, main.Id),
            Postings = _state.Postings.AddRange(postings),
            Documents = _state.Documents.AddRange(documents.Select(item => KeyValuePair.Create(item.Id, item)))
        };
    }

    public Task<InventoryState> ReadAsync(CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(_state);
        }
    }

    public Task<TResult> WriteAsync<TResult>(Func<InventoryState, (InventoryState State, TResult Result)> transaction,
        CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var (next, result) = transaction(_state);
            cancellationToken.ThrowIfCancellationRequested();
            _state = next;
            return Task.FromResult(result);
        }
    }
}

public sealed class InMemoryInventoryCatalogReader(InMemoryInventoryOptions options) : IInventoryCatalogReader
{
    internal static readonly System.Collections.Immutable.ImmutableArray<InventoryItemDto> Samples =
    [
        new(new("8919b8c4-6914-486d-aefa-6f806ce76e01"), "اسانس بهارنارنج", StockUnit.Weighed, 14000),
        new(new("8919b8c4-6914-486d-aefa-6f806ce76e02"), "ادکلن چوب صندل", StockUnit.Counted, 270000),
        new(new("8919b8c4-6914-486d-aefa-6f806ce76e03"), "شیشه ۳۰ میلی‌لیتری", StockUnit.Counted, 32000),
        new(new("8919b8c4-6914-486d-aefa-6f806ce76e04"), "بادی اسپلش وانیل", StockUnit.Counted, 150000),
        new(new("8919b8c4-6914-486d-aefa-6f806ce76e05"), "فیکساتور", StockUnit.Weighed, null)
    ];

    public Task<InventoryItemsResult> ReadAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(new InventoryItemsResult(options.CatalogAvailable, options.CatalogAvailable ? Samples : []));
    }
}
