using System.Collections.Immutable;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Inventory.Commands;
using Chabokyaar.Application.Modules.Inventory.DTOs;
using Chabokyaar.Application.Modules.Inventory.Ports;
using Core.Inventory.Enums;
using Core.Inventory.Exceptions;

namespace Chabokyaar.Application.Modules.Inventory.Services;

public sealed class CountWorkflows(IInventoryRepository repository, IInventoryCatalogReader catalog, TimeProvider clock)
{
    public Task<InventoryResult<CountDocumentDto>> StartAsync(StartCountCommand command, CancellationToken token) =>
        repository.WriteAsync(state => WarehouseWorkflows.Write(state, () =>
        {
            if (command.DocumentId == Guid.Empty)
                throw new InventoryDomainException("شناسهٔ شمارش معتبر نیست.", "INV.INVALID_DOCUMENT");
            if (state.Counts.TryGetValue(command.DocumentId, out var existing))
                return existing.WarehouseId == command.WarehouseId ? (state, existing)
                    : throw new InventoryDomainException("این شناسه برای انبار دیگری ثبت شده است.", "INV.COUNT_WAREHOUSE_CONFLICT");
            WarehouseWorkflows.RequireActiveWarehouse(state, command.WarehouseId);
            var document = new CountDocumentDto(command.DocumentId, command.WarehouseId, [], null);
            return (state with { Counts = state.Counts.Add(document.Id, document) }, document);
        }), token);

    public async Task<InventoryResult<CountDocumentDto>> SaveAsync(SaveCountLineCommand command, CancellationToken token)
    {
        var items = await catalog.ReadAsync(token);
        return await repository.WriteAsync(state => WarehouseWorkflows.Write(state, () =>
        {
            var document = RequireCount(state, command.DocumentId);
            if (document.PostedAt is not null)
                throw new InventoryDomainException("شمارش قطعی قابل تغییر نیست.", "INV.ALREADY_POSTED");
            WarehouseWorkflows.RequireActiveWarehouse(state, document.WarehouseId);
            StockWorkflows.RequireCatalog(items);
            var item = InventoryReadService.KnownItems(state, items).FirstOrDefault(item => item.Id == command.Line.ProductId)
                ?? throw new InventoryDomainException("کالا پیدا نشد.", "INV.PRODUCT_NOT_FOUND");
            var index = IndexOf(document.Lines, item.Id);
            var input = command.Line;
            var countedThrough = input.CountedThrough ?? state.Postings.Count;
            if (countedThrough < 0 || countedThrough > state.Postings.Count)
                throw new InventoryDomainException("نقطهٔ ثبت شمارش معتبر نیست.", "INV.INVALID_COUNT_CURSOR");
            if (index >= 0 && !command.Recount && input.Quantity == document.Lines[index].Input.Quantity &&
                input.CountedThrough is null)
                countedThrough = document.Lines[index].CountedThrough;
            if (input.Quantity < 0 || (item.Unit == StockUnit.Counted ? decimal.Truncate(input.Quantity) != input.Quantity
                : decimal.Round(input.Quantity, 3) != input.Quantity))
                throw new InventoryDomainException("مقدار شمارش با واحد کالا سازگار نیست.", "INV.INVALID_COUNT_QUANTITY");
            var entry = new CountLineDto(input with { CountedThrough = null }, countedThrough);
            document = document with
            {
                Lines = index < 0 ? document.Lines.Add(entry) : document.Lines.SetItem(index, entry)
            };
            return (state with { Counts = state.Counts.SetItem(document.Id, document) }, document);
        }), token);
    }

    public async Task<InventoryResult<CountDocumentDto>> FillAsync(FillUncountedPageCommand command, CancellationToken token)
    {
        var items = await catalog.ReadAsync(token);
        return await repository.WriteAsync(state => WarehouseWorkflows.Write(state, () =>
        {
            var document = RequireCount(state, command.DocumentId);
            if (document.PostedAt is not null)
                throw new InventoryDomainException("شمارش قطعی قابل تغییر نیست.", "INV.ALREADY_POSTED");
            WarehouseWorkflows.RequireActiveWarehouse(state, document.WarehouseId);
            var rows = Review(state, document, items, new InventoryLedger(state)).ToDictionary(row => row.ProductId);
            foreach (var id in command.ProductIds.Distinct())
            {
                if (!rows.TryGetValue(id, out var row))
                    throw new InventoryDomainException("ردیف شمارش پیدا نشد.", "INV.PRODUCT_NOT_FOUND");
                if (row.Counted is null)
                    document = document with { Lines = document.Lines.Add(new(new(id, row.Recorded), state.Postings.Count)) };
            }
            return (state with { Counts = state.Counts.SetItem(document.Id, document) }, document);
        }), token);
    }

    public async Task<InventoryResult<CountDocumentDto>> PostAsync(PostCountCommand command, CancellationToken token)
    {
        var snapshot = await repository.ReadAsync(token);
        if (snapshot.Counts.TryGetValue(command.DocumentId, out var existing) && existing.PostedAt is not null)
            return new(existing);
        var items = await catalog.ReadAsync(token);
        return await repository.WriteAsync(state =>
        {
            int? line = null;
            var (next, result) = WarehouseWorkflows.Write(state, () =>
            {
                var document = RequireCount(state, command.DocumentId);
                if (document.PostedAt is not null)
                    return (state, document);
                WarehouseWorkflows.RequireActiveWarehouse(state, document.WarehouseId);
                var ledger = new InventoryLedger(state);
                var rows = Review(state, document, items, ledger).ToArray();
                var postings = ImmutableArray.CreateBuilder<InventoryPosting>();
                var lines = ImmutableArray.CreateBuilder<CountLineDto>();
                var at = clock.GetUtcNow();
                for (var index = 0; index < rows.Length; index++)
                {
                    token.ThrowIfCancellationRequested();
                    line = index + 1;
                    var row = rows[index];
                    if (row.Effective is null)
                        throw new InventoryDomainException($"شمارش «{row.Name}» وارد نشده است.", "INV.COUNT_REQUIRED");
                    if (row.RequiresReview)
                        throw new InventoryDomainException($"شمارش «{row.Name}» را بازبینی کنید.", "INV.COUNT_REVIEW_REQUIRED");
                    if (row.RequiresReason)
                        throw new InventoryDomainException($"علت کسری «{row.Name}» را وارد کنید.", "INV.REASON_REQUIRED");
                    if (row.RequiresCost)
                        throw new InventoryDomainException($"بهای واحد «{row.Name}» را وارد کنید.", "INV.COST_REQUIRED");

                    var entry = document.Lines[IndexOf(document.Lines, row.ProductId)];
                    var core = ledger.GetLedger(row.ProductId, row.Unit);
                    var cost = row.Difference is > 0 && core.AverageUnitCostTomans is null
                        ? entry.Input.SurplusUnitCostTomans : null;
                    var posting = new InventoryPosting(Guid.NewGuid(), row.Unit, StockOperation.Opening,
                        new(row.ProductId, row.Effective.Value, document.WarehouseId, UnitCostTomans: cost), at, IsCount: true);
                    if (ledger.Apply(posting))
                    {
                        postings.Add(posting);
                        entry = entry with { MovementId = posting.Id };
                    }
                    lines.Add(entry);
                }
                document = document with { Lines = lines.ToImmutable(), PostedAt = at };
                return (state with
                {
                    Counts = state.Counts.SetItem(document.Id, document),
                    Postings = state.Postings.AddRange(postings)
                }, document);
            });
            return (next, result.Error is null ? result : result with { Line = line });
        }, token);
    }

    internal static IEnumerable<CountReviewRowDto> Review(InventoryState state, CountDocumentDto document,
        InventoryItemsResult products, InventoryLedger ledger)
    {
        StockWorkflows.RequireCatalog(products);
        var saved = document.Lines.ToDictionary(line => line.Input.ProductId);
        return InventoryReadService.KnownItems(state, products)
            .Select(item =>
            {
                var core = ledger.GetLedger(item.Id, item.Unit);
                var recorded = ledger.Quantity(core, document.WarehouseId);
                var entry = saved.GetValueOrDefault(item.Id);
                var effective = entry is null ? (decimal?)null : entry.Input.Quantity +
                    state.Postings.Skip(checked((int)entry.CountedThrough))
                        .Where(posting => posting.Line.ProductId == item.Id)
                        .Select(ledger.Describe)
                        .Sum(movement => (movement.WarehouseDestinationId == document.WarehouseId ? movement.Quantity : 0) -
                            (movement.WarehouseSourceId == document.WarehouseId ? movement.Quantity : 0));
                var difference = effective - recorded;
                return new CountReviewRowDto(item.Id, item.Name, item.Unit, recorded, entry?.Input.Quantity,
                    effective, difference, difference is < 0 && string.IsNullOrWhiteSpace(entry?.Input.ShortageReason),
                    difference is > 0 && core.AverageUnitCostTomans is null && entry?.Input.SurplusUnitCostTomans is null,
                    effective is < 0, state.Postings.Count);
            })
            .Where(row => row.Recorded != 0 || saved.ContainsKey(row.ProductId));
    }

    internal static CountDocumentDto RequireCount(InventoryState state, Guid id) =>
        state.Counts.TryGetValue(id, out var document) ? document :
            throw new InventoryDomainException("سند شمارش پیدا نشد.", "INV.COUNT_NOT_FOUND");

    private static int IndexOf(ImmutableArray<CountLineDto> lines, Guid productId)
    {
        for (var index = 0; index < lines.Length; index++)
            if (lines[index].Input.ProductId == productId)
                return index;
        return -1;
    }
}
