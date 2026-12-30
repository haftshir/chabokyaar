using System.Collections.Immutable;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Inventory.DTOs;
using Chabokyaar.Application.Modules.Inventory.Ports;
using Chabokyaar.Application.Modules.Inventory.Queries;
using Core.Inventory.Exceptions;
using Core.Inventory.Enums;

namespace Chabokyaar.Application.Modules.Inventory.Services;

public sealed class InventoryReadService(IInventoryRepository repository, IInventoryCatalogReader catalog)
{
    public Task<InventoryResult<IReadOnlyList<WarehouseDto>>> WarehousesAsync(CancellationToken token, bool activeOnly = false) =>
        Read<IReadOnlyList<WarehouseDto>>(state => state.Warehouses.Values.Where(item => !activeOnly || item.IsActive)
            .OrderBy(item => item.Code).ToImmutableArray(), token);

    public Task<InventoryResult<WarehouseDefaultsDto>> DefaultsAsync(CancellationToken token) => Read(state => state.Defaults, token);

    public Task<InventoryResult<PagedResult<StockDocumentDto>>> DocumentsAsync(GetStockDocumentsQuery query, CancellationToken token) =>
        Read(state => Page(state.Documents.Values.Where(item => query.DocumentId is null || query.DocumentId == item.Id)
            .OrderByDescending(item => item.PostedAt).ThenBy(item => item.Id), query.PageNumber, query.PageSize), token);

    public Task<InventoryResult<PagedResult<CountDocumentDto>>> CountsAsync(GetCountDocumentsQuery query, CancellationToken token) =>
        Read(state => Page(state.Counts.Values.Where(item => query.DocumentId is null || query.DocumentId == item.Id)
            .OrderByDescending(item => item.PostedAt).ThenBy(item => item.Id), query.PageNumber, query.PageSize), token);

    public async Task<InventoryResult<PagedResult<CountReviewRowDto>>> ReviewAsync(ReviewCountQuery query, CancellationToken token)
    {
        var products = await catalog.ReadAsync(token);
        return await Read(state =>
        {
            var count = CountWorkflows.RequireCount(state, query.DocumentId);
            if (count.PostedAt is not null)
                throw new InventoryDomainException("برای شمارش قطعی سند انبارگردانی را مشاهده کنید.", "INV.ALREADY_POSTED");
            return Page(CountWorkflows.Review(state, count, products, new InventoryLedger(state))
                .Where(row => string.IsNullOrWhiteSpace(query.SearchTerm) ||
                    row.Name.Contains(query.SearchTerm.Trim(), StringComparison.OrdinalIgnoreCase)), query.PageNumber, query.PageSize);
        }, token);
    }

    public async Task<InventoryResult<CountSummaryDto>> CountSummaryAsync(GetCountSummaryQuery query, CancellationToken token)
    {
        var products = await catalog.ReadAsync(token);
        return await Read(state =>
        {
            var count = CountWorkflows.RequireCount(state, query.DocumentId);
            if (count.PostedAt is not null)
                throw new InventoryDomainException("شمارش قطعی است.", "INV.ALREADY_POSTED");
            var rows = CountWorkflows.Review(state, count, products, new InventoryLedger(state)).ToArray();
            return new CountSummaryDto(rows.Length, rows.Count(row => row.Counted is not null),
                rows.Count(row => row.Counted is null), rows.Count(row => row.Difference < 0),
                rows.Count(row => row.Difference > 0), rows.Count(row => row.Difference == 0));
        }, token);
    }

    public async Task<InventoryResult<PagedResult<InventoryBalanceDto>>> BalancesAsync(GetInventoryBalancesQuery query, CancellationToken token)
    {
        var products = await catalog.ReadAsync(token);
        return await Read(state => Page(Balances(state, products, query.WarehouseId, query.ProductId),
            query.PageNumber, query.PageSize), token);
    }

    public Task<InventoryResult<PagedResult<MovementDto>>> MovementsAsync(GetStockMovementsQuery query, CancellationToken token) =>
        Read(state =>
        {
            ValidateWarehouse(state, query.WarehouseId);
            if (query.ProductId == Guid.Empty || query.From > query.To ||
                query.Kind is { } kind && !Enum.IsDefined(kind))
                throw new InventoryDomainException("فیلتر کاردکس معتبر نیست.", "INV.INVALID_FILTER");
            var ledger = new InventoryLedger(state);
            var reversed = state.Postings.Where(posting => posting.Operation == StockOperation.Reverse && posting.Line.OriginalMovementId.HasValue)
                .GroupBy(posting => posting.Line.OriginalMovementId!.Value)
                .ToDictionary(group => group.Key, group => group.Sum(posting => posting.Line.Quantity));
            decimal balance = 0;
            var rows = new List<MovementDto>();
            foreach (var posting in state.Postings.Where(posting => posting.Line.ProductId == query.ProductId))
            {
                token.ThrowIfCancellationRequested();
                var move = ledger.Describe(posting);
                bool source = move.WarehouseSourceId.HasValue && (query.WarehouseId is null || move.WarehouseSourceId == query.WarehouseId);
                bool destination = move.WarehouseDestinationId.HasValue && (query.WarehouseId is null || move.WarehouseDestinationId == query.WarehouseId);
                balance += (destination ? move.Quantity : 0) - (source ? move.Quantity : 0);
                if ((!source && !destination) || move.PostedAt < query.From || move.PostedAt > query.To ||
                    (query.Kind.HasValue && move.Kind != query.Kind))
                    continue;
                rows.Add(move with { BalanceAfter = balance, RemainingTransferReversalQuantity =
                    move.Kind == Core.Inventory.Enums.StockMovementKind.Transfer && move.ReversesMovementId is null
                        ? move.Quantity - reversed.GetValueOrDefault(move.Id) : 0 });
            }
            return Page(rows.AsEnumerable().Reverse().OrderByDescending(move => move.PostedAt),
                query.PageNumber, query.PageSize);
        }, token);

    public async Task<InventoryResult<ReplacementReportDto>> ReplacementAsync(GetReplacementReportQuery query, CancellationToken token)
    {
        var products = await catalog.ReadAsync(token);
        return await Read(state =>
        {
            StockWorkflows.RequireCatalog(products);
            var prices = products.Items.ToDictionary(item => item.Id, item => item.ReplacementPriceTomans);
            var balances = Balances(state, products, query.WarehouseId, null).Where(item => item.Quantity > 0).ToArray();
            return new ReplacementReportDto(balances.Length,
                balances.GroupBy(item => item.Unit).ToImmutableDictionary(group => group.Key, group => group.Sum(item => item.Quantity)),
                balances.Sum(item => item.Quantity * (prices.GetValueOrDefault(item.ProductId) ?? 0)),
                balances.Where(item => prices.GetValueOrDefault(item.ProductId) is null)
                    .Select(item => item.ProductId).ToImmutableArray());
        }, token);
    }

    public async Task<InventoryResult<ReplacementDashboardDto>> ReplacementDashboardAsync(CancellationToken token)
    {
        var products = await catalog.ReadAsync(token);
        return await Read(state =>
        {
            StockWorkflows.RequireCatalog(products);
            var ledger = new InventoryLedger(state);
            var items = KnownItems(state, products).ToArray();
            var totalItems = items.Select(item => (Item: item,
                Quantity: ledger.Quantity(ledger.GetLedger(item.Id, item.Unit), null)))
                .Where(entry => entry.Quantity > 0).ToArray();

            var warehouses = state.Warehouses.Values.OrderBy(warehouse => warehouse.Code)
                .Select(warehouse =>
                {
                    token.ThrowIfCancellationRequested();
                    var balances = items.Select(item => (Item: item,
                        Quantity: ledger.Quantity(ledger.GetLedger(item.Id, item.Unit), warehouse.Id)))
                        .Where(entry => entry.Quantity > 0).ToArray();
                    var replacementValue = balances.Sum(entry => entry.Quantity * (entry.Item.ReplacementPriceTomans ?? 0m));
                    return new ReplacementWarehouseDto(warehouse.Id, warehouse.Name,
                        balances.Where(entry => entry.Item.Unit == StockUnit.Counted).Sum(entry => entry.Quantity),
                        balances.Where(entry => entry.Item.IsFragranceEssence).Sum(entry => entry.Quantity),
                        replacementValue, replacementValue * 1.25m,
                        balances.Count(entry => entry.Item.ReplacementPriceTomans is null));
                }).ToImmutableArray();

            return new ReplacementDashboardDto(totalItems.Length,
                totalItems.Where(entry => entry.Item.Unit == StockUnit.Counted).Sum(entry => entry.Quantity),
                totalItems.Where(entry => entry.Item.Unit == StockUnit.Weighed).Sum(entry => entry.Quantity),
                totalItems.Sum(entry => entry.Quantity * (entry.Item.ReplacementPriceTomans ?? 0m)),
                totalItems.Count(entry => entry.Item.ReplacementPriceTomans is null), warehouses);
        }, token);
    }

    private static IEnumerable<InventoryBalanceDto> Balances(InventoryState state, InventoryItemsResult products,
        Guid? warehouseId, Guid? productId)
    {
        ValidateWarehouse(state, warehouseId);
        var ledger = new InventoryLedger(state);
        return KnownItems(state, products).Where(item => productId is null || item.Id == productId)
            .Select(item =>
            {
                var core = ledger.GetLedger(item.Id, item.Unit);
                return new InventoryBalanceDto(item.Id, item.Name, item.Unit, ledger.Quantity(core, warehouseId),
                    core.AverageUnitCostTomans, warehouseId);
            });
    }

    internal static IEnumerable<InventoryItemDto> KnownItems(InventoryState state, InventoryItemsResult products) =>
        products.Items.Concat(state.Postings.DistinctBy(posting => posting.Line.ProductId)
            .Select(posting => new InventoryItemDto(posting.Line.ProductId, posting.Line.ProductId.ToString(),
                posting.Unit, null)))
            .DistinctBy(item => item.Id).OrderBy(item => item.Name, StringComparer.Ordinal).ThenBy(item => item.Id);

    private static void ValidateWarehouse(InventoryState state, Guid? warehouseId)
    {
        if (warehouseId is { } id)
            WarehouseWorkflows.RequireWarehouse(state, id);
    }

    private async Task<InventoryResult<T>> Read<T>(Func<InventoryState, T> read, CancellationToken token)
    {
        var state = await repository.ReadAsync(token);
        return WarehouseWorkflows.Write(state, () => (state, read(state))).Result;
    }

    private static PagedResult<T> Page<T>(IEnumerable<T> items, int number, int size)
    {
        if (number < 1 || size is < 1 or > 200)
            throw new InventoryDomainException("صفحه یا اندازهٔ آن معتبر نیست.", "INV.INVALID_PAGE");
        var rows = items.ToArray();
        var offset = (long)(number - 1) * size;
        return new(offset >= rows.Length ? [] : rows.Skip((int)offset).Take(size).ToImmutableArray(), rows.Length, number, size);
    }
}
