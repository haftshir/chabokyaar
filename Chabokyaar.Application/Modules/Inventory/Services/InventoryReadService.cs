using System.Collections.Immutable;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Inventory.DTOs;
using Chabokyaar.Application.Modules.Inventory.Ports;
using Chabokyaar.Application.Modules.Inventory.Queries;
using Core.Inventory.Exceptions;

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
            var ledger = new InventoryLedger(state);
            return Page(state.Postings.Reverse().Where(posting => posting.Line.ProductId == query.ProductId)
                .Select(ledger.Describe).Where(move => query.WarehouseId is null ||
                    move.WarehouseSourceId == query.WarehouseId || move.WarehouseDestinationId == query.WarehouseId),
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
