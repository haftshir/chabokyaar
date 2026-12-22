using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Catalog.Commands;
using Chabokyaar.Application.Modules.Catalog.DTOs;
using Chabokyaar.Application.Modules.Catalog.Services;
using Chabokyaar.Application.Modules.Inventory.Commands;
using Chabokyaar.Application.Modules.Inventory.DTOs;
using Chabokyaar.Application.Modules.Inventory.Ports;
using Chabokyaar.Application.Modules.Inventory.Queries;
using Core.Catalog.Entities;
using Core.Catalog.Services;
using Core.Catalog.ValueObjects;
using Core.Inventory.Entities;
using Core.Inventory.Enums;
using Core.Inventory.Exceptions;
using Core.SharedKernel;
using System.Collections.Immutable;

namespace Chabokyaar.Application.Modules.Inventory.Services;

public sealed class StockAlertWorkflows(IInventoryRepository repository, IInventoryCatalogReader catalog, StockWorkflows stocks) :
    ICommandHandler<SaveGroupTransferDraftCommand, InventoryResult<StockDocumentDto>>,
    ICommandHandler<SetStockThresholdCommand, InventoryResult<StockThresholdDto>>,
    ICommandHandler<SetGroupStockThresholdCommand, InventoryResult<IReadOnlyList<StockThresholdDto>>>,
    ICommandHandler<SetCategoryStockThresholdDefaultCommand, InventoryResult<CategoryStockThresholdDefaultDto>>,
    ICommandHandler<SetCatalogItemActiveCommand, InventoryResult<CatalogItemDto>>,
    ICommandHandler<SetGroupCatalogItemsActiveCommand, InventoryResult<IReadOnlyList<CatalogItemDto>>>,
    IQueryHandler<GetStockThresholdQuery, InventoryResult<StockThresholdDto>>,
    IQueryHandler<GetInventoryAlertSummaryQuery, InventoryResult<InventoryAlertSummaryDto>>,
    IQueryHandler<GetInventoryAlertProductsQuery, InventoryResult<PagedResult<InventoryAlertProductDto>>>
{
    public Task<InventoryResult<StockDocumentDto>> HandleAsync(SaveGroupTransferDraftCommand command, CancellationToken cancellationToken = default)
    {
        if (command.SourceId == Guid.Empty || command.DestinationId == Guid.Empty || command.SourceId == command.DestinationId ||
            command.Lines.IsDefaultOrEmpty || command.Lines.Select(line => line.ProductId).Distinct().Count() != command.Lines.Length)
            return Task.FromResult(new InventoryResult<StockDocumentDto>(null, new("INV.INVALID_TRANSFER", "مبدأ، مقصد و اقلام انتقال را بررسی کنید.")));
        return stocks.SaveAsync(new(command.DocumentId, StockOperation.Transfer,
            [.. command.Lines.Select(line => new StockLineInputDto(line.ProductId, line.Quantity, command.SourceId, command.DestinationId))]), cancellationToken);
    }

    public Task<InventoryResult<StockThresholdDto>> HandleAsync(GetStockThresholdQuery query, CancellationToken cancellationToken = default) =>
        Read(state => DescribeThreshold(state, RequireItem(state, query.ProductId), new InventoryLedger(state), Defaults(state)), cancellationToken);

    public Task<InventoryResult<StockThresholdDto>> HandleAsync(SetStockThresholdCommand command, CancellationToken cancellationToken = default) =>
        Write(state => ApplyThreshold(state, new(command.ProductId, command.CustomQuantity, command.IsEnabled)), cancellationToken);

    public Task<InventoryResult<IReadOnlyList<StockThresholdDto>>> HandleAsync(SetGroupStockThresholdCommand command, CancellationToken cancellationToken = default) =>
        WriteGroup<StockThresholdDto>(state =>
        {
            var next = state;
            var values = ImmutableArray.CreateBuilder<StockThresholdDto>();
            var seen = new HashSet<Guid>();
            for (var index = 0; index < command.Lines.Length; index++)
            {
                try
                {
                    var line = command.Lines[index];
                    RequireUnique(seen, line.ProductId);
                    var (updated, value) = ApplyThreshold(next, line);
                    next = updated;
                    values.Add(value);
                }
                catch (DomainException error) { return (state, Failure<StockThresholdDto>(error, index)); }
            }
            return (next, new(values.ToImmutable()));
        }, command.Lines.IsDefaultOrEmpty, cancellationToken);

    public Task<InventoryResult<CategoryStockThresholdDefaultDto>> HandleAsync(SetCategoryStockThresholdDefaultCommand command, CancellationToken cancellationToken = default) =>
        Write(state =>
        {
            CatalogWorkflows.Categories.RequireLeaf(command.CategoryId);
            Defaults(state).SetCategoryDefault(command.CategoryId, command.Unit, command.Quantity);
            var next = state with { ThresholdCategoryDefaults = state.ThresholdCategoryDefaults.SetItem((command.CategoryId, command.Unit), command.Quantity) };
            return (next, new CategoryStockThresholdDefaultDto(command.CategoryId, command.Unit, command.Quantity));
        }, cancellationToken);

    public Task<InventoryResult<CatalogItemDto>> HandleAsync(SetCatalogItemActiveCommand command, CancellationToken cancellationToken = default) =>
        Write(state =>
        {
            var item = RequireItem(state, command.ProductId);
            var description = CatalogWorkflows.Describe(state.Catalog, item);
            if (command.IsActive) CatalogItemPolicy.Activate(item, state.Catalog.Items);
            else item.Archive();
            return (state, description with { IsActive = item.IsActive });
        }, cancellationToken, completeAtomically: true);

    public Task<InventoryResult<IReadOnlyList<CatalogItemDto>>> HandleAsync(SetGroupCatalogItemsActiveCommand command, CancellationToken cancellationToken = default) =>
        WriteGroup<CatalogItemDto>(state =>
        {
            var seen = new HashSet<Guid>();
            var items = new List<(CatalogItem Item, bool Original, bool Desired, CatalogItemDto Description)>();
            var index = 0;
            try
            {
                for (; index < command.Lines.Length; index++)
                {
                    var line = command.Lines[index];
                    RequireUnique(seen, line.ProductId);
                    var item = RequireItem(state, line.ProductId);
                    items.Add((item, item.IsActive, line.IsActive, CatalogWorkflows.Describe(state.Catalog, item)));
                }
                // Apply deactivations first so validation uses the requested final active set.
                foreach (var entry in items.Where(entry => !entry.Desired)) entry.Item.Archive();
                for (index = 0; index < items.Count; index++)
                    if (items[index].Desired) CatalogItemPolicy.Activate(items[index].Item, state.Catalog.Items);
                return (state, new(items.Select(entry => entry.Description with { IsActive = entry.Item.IsActive }).ToImmutableArray()));
            }
            catch (DomainException error)
            {
                RestoreStatuses(state, items);
                return (state, Failure<CatalogItemDto>(error, index));
            }
            catch
            {
                RestoreStatuses(state, items);
                throw;
            }
        }, command.Lines.IsDefaultOrEmpty, cancellationToken, completeAtomically: true);

    private static void RestoreStatuses(InventoryState state, List<(CatalogItem Item, bool Original, bool Desired, CatalogItemDto Description)> items)
    {
        foreach (var entry in items.Where(entry => !entry.Original)) entry.Item.Archive();
        foreach (var entry in items.Where(entry => entry.Original)) CatalogItemPolicy.Activate(entry.Item, state.Catalog.Items);
    }

    private static void RequireUnique(HashSet<Guid> seen, Guid id)
    {
        if (!seen.Add(id)) throw new InventoryDomainException("کالا در چند ردیف تکرار شده است.", "INV.DUPLICATE_PRODUCT");
    }

    private static InventoryResult<IReadOnlyList<T>> Failure<T>(DomainException error, int index) =>
        new(null, new(error.Code, error.Message), index + 1);

    private async Task<InventoryResult<IReadOnlyList<T>>> WriteGroup<T>(
        Func<InventoryState, (InventoryState State, InventoryResult<IReadOnlyList<T>> Result)> operation,
        bool empty, CancellationToken token, bool completeAtomically = false)
    {
        if (empty) return new(null, new("INV.EMPTY_GROUP", "حداقل یک کالا انتخاب کنید."));
        try
        {
            StockWorkflows.RequireCatalog(await catalog.ReadAsync(token));
            return await repository.WriteAsync(state =>
            {
                token.ThrowIfCancellationRequested();
                return operation(state);
            }, completeAtomically ? CancellationToken.None : token);
        }
        catch (DomainException error) { return new(null, new(error.Code, error.Message)); }
    }

    private static (InventoryState State, StockThresholdDto Value) ApplyThreshold(InventoryState state, StockThresholdInputDto line)
    {
        var item = RequireItem(state, line.ProductId);
        var threshold = new StockThreshold(item.Id, Unit(item));
        if (line.CustomQuantity is < 0)
            throw new InventoryDomainException("آستانه نمی‌تواند منفی باشد.", "INVENTORY_INVALID_THRESHOLD");
        if (line.CustomQuantity is { } quantity)
            threshold.SetCustomQuantity(threshold.Unit == StockUnit.Weighed ? decimal.Round(quantity, 3, MidpointRounding.AwayFromZero) : quantity);
        var next = state with { Thresholds = state.Thresholds.SetItem(item.Id, new(threshold.CustomQuantity, line.IsEnabled)) };
        return (next, DescribeThreshold(next, item, new InventoryLedger(next), Defaults(next)));
    }

    public Task<InventoryResult<InventoryAlertSummaryDto>> HandleAsync(GetInventoryAlertSummaryQuery query, CancellationToken cancellationToken = default) =>
        Read(state =>
        {
            var alerts = Alerts(state).ToArray();
            return new InventoryAlertSummaryDto(alerts.Count(row => row.AlertKind == InventoryAlertKind.LowStock),
                alerts.Count(row => row.AlertKind == InventoryAlertKind.OutOfStock));
        }, cancellationToken);

    public Task<InventoryResult<PagedResult<InventoryAlertProductDto>>> HandleAsync(GetInventoryAlertProductsQuery query, CancellationToken cancellationToken = default) =>
        Read(state =>
        {
            if ((query.Kind is { } kind && !Enum.IsDefined(kind)) || query.PageNumber < 1 || query.PageSize is < 1 or > 200)
                throw new InventoryDomainException("فیلتر یا صفحه‌بندی معتبر نیست.", "INV.INVALID_ALERT_QUERY");
            if (query.WarehouseId is { } warehouseId) WarehouseWorkflows.RequireWarehouse(state, warehouseId);
            var matching = CatalogWorkflows.Filter(state.Catalog, query.SearchTerm, query.CategoryId, query.Brand).Select(item => item.Id).ToHashSet();
            return CatalogWorkflows.Page(Alerts(state, query.WarehouseId).Where(row => (query.Kind is null || row.AlertKind == query.Kind) && matching.Contains(row.Item.Id))
                .OrderBy(row => row.Item.Name).ThenBy(row => row.Item.Id), query.PageNumber, query.PageSize);
        }, cancellationToken);

    private async Task<InventoryResult<T>> Read<T>(Func<InventoryState, T> read, CancellationToken token) =>
        await Write(state => (state, read(state)), token);

    private async Task<InventoryResult<T>> Write<T>(Func<InventoryState, (InventoryState State, T Value)> operation, CancellationToken token, bool completeAtomically = false)
    {
        try
        {
            StockWorkflows.RequireCatalog(await catalog.ReadAsync(token));
            return await repository.WriteAsync(state =>
            {
                token.ThrowIfCancellationRequested();
                try
                {
                    var (next, value) = operation(state);
                    return (next, new InventoryResult<T>(value));
                }
                catch (DomainException error)
                {
                    return (state, new InventoryResult<T>(default, new(error.Code, error.Message)));
                }
            }, completeAtomically ? CancellationToken.None : token);
        }
        catch (DomainException error) { return new(default, new(error.Code, error.Message)); }
    }

    private static CatalogItem RequireItem(InventoryState state, Guid id) => state.Catalog.Items.FirstOrDefault(item => item.Id == id)
        ?? throw new InventoryDomainException("کالا پیدا نشد.", "INV.PRODUCT_NOT_FOUND");

    private static StockUnit Unit(CatalogItem item) => item.Unit == CatalogUnit.Counted ? StockUnit.Counted : StockUnit.Weighed;

    private static StockThresholdDefaults Defaults(InventoryState state)
    {
        var defaults = new StockThresholdDefaults();
        foreach (var category in CatalogWorkflows.Categories.Categories)
        {
            if (category.Title == "شیشه") defaults.SetCategoryDefault(category.Id, StockUnit.Counted, 10);
            if (category.Title == "عطر گرمی") defaults.SetCategoryDefault(category.Id, StockUnit.Weighed, 250);
            if (category.Title == "فیکساتور") defaults.SetCategoryDefault(category.Id, StockUnit.Weighed, 2000);
        }
        foreach (var entry in state.ThresholdCategoryDefaults)
            defaults.SetCategoryDefault(entry.Key.CategoryId, entry.Key.Unit, entry.Value);
        return defaults;
    }

    private static StockThresholdDto DescribeThreshold(InventoryState state, CatalogItem item, InventoryLedger ledger, StockThresholdDefaults defaults)
    {
        var threshold = new StockThreshold(item.Id, Unit(item));
        if (state.Thresholds.TryGetValue(item.Id, out var settings))
        {
            if (settings.CustomQuantity is { } custom) threshold.SetCustomQuantity(custom);
            if (!settings.IsEnabled) threshold.Disable();
        }
        var defaultQuantity = defaults.Resolve(item.CategoryId, threshold.Unit);
        var category = CatalogWorkflows.Categories.RequireLeaf(item.CategoryId).Title;
        var hasCategoryDefault = state.ThresholdCategoryDefaults.ContainsKey((item.CategoryId, threshold.Unit)) ||
            (category == "شیشه" && threshold.Unit == StockUnit.Counted) ||
            (category is "عطر گرمی" or "فیکساتور" && threshold.Unit == StockUnit.Weighed);
        var source = threshold.CustomQuantity.HasValue ? ThresholdSource.Custom : defaultQuantity is null ? ThresholdSource.None :
            hasCategoryDefault ? ThresholdSource.Category : ThresholdSource.Unit;
        var productLedger = ledger.GetLedger(item.Id, threshold.Unit);
        return new(item.Id, threshold.Unit, threshold.CustomQuantity, defaultQuantity, threshold.ResolveQuantity(defaults, item.CategoryId),
            source, threshold.IsEnabled, item.IsActive, productLedger.TotalQuantity, threshold.IsLowStock(productLedger, defaults, item.CategoryId, item.IsActive));
    }

    private static IEnumerable<InventoryAlertProductDto> Alerts(InventoryState state, Guid? warehouseId = null)
    {
        var ledger = new InventoryLedger(state);
        var defaults = Defaults(state);
        var warehouses = state.Warehouses.Values.Where(warehouse => warehouseId is null || warehouse.Id == warehouseId)
            .OrderBy(warehouse => warehouse.Name).ThenBy(warehouse => warehouse.Id).ToArray();
        foreach (var item in state.Catalog.Items.Where(item => item.IsActive))
        {
            var threshold = DescribeThreshold(state, item, ledger, defaults);
            if (threshold.TotalQuantity > 0 && !threshold.IsLowStock) continue;
            var category = CatalogWorkflows.Categories.RequireLeaf(item.CategoryId);
            var path = new List<string> { category.Title };
            while (category.ParentId is Guid parent)
            {
                category = CatalogWorkflows.Categories.Categories.Single(entry => entry.Id == parent);
                path.Insert(0, category.Title);
            }
            var spec = item.Specification;
            var model = state.Catalog.Products.FirstOrDefault(product => product.Id == spec.ProductProfileId)?.Model;
            var productLedger = ledger.GetLedger(item.Id, threshold.Unit);
            var balances = warehouses.Select(warehouse => new InventoryAlertWarehouseBalanceDto(warehouse.Id, warehouse.Name,
                ledger.Quantity(productLedger, warehouse.Id))).ToImmutableArray();
            yield return new(CatalogWorkflows.Describe(state.Catalog, item), path[0], string.Join(" / ", path), spec.Kind,
                spec.BottleVolumeMl, spec.Edition, spec.EssenceQuality, spec.Scent, spec.PackageType, spec.FixativeType, model,
                threshold.TotalQuantity, threshold.EffectiveQuantity, threshold.TotalQuantity == 0 ? InventoryAlertKind.OutOfStock : InventoryAlertKind.LowStock,
                balances);
        }
    }
}
