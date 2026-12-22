using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Catalog.Commands;
using Chabokyaar.Application.Modules.Catalog.DTOs;
using Chabokyaar.Application.Modules.Inventory.Commands;
using Chabokyaar.Application.Modules.Inventory.DTOs;
using Chabokyaar.Application.Modules.Inventory.Fakes;
using Chabokyaar.Application.Modules.Inventory.Queries;
using Chabokyaar.Application.Modules.Inventory.Ports;
using Core.Catalog.Entities;
using Core.Catalog.Services;
using Core.Catalog.ValueObjects;
using Core.SharedKernel;
using Core.Inventory.Enums;
using Microsoft.Extensions.DependencyInjection;

namespace Chabokyaar.Application.UnitTests.Inventory;

public sealed class StockAlertWorkflowTests
{
    [Fact]
    public async Task GroupThresholdFailurePreservesAllSettingsAndRetryCommits()
    {
        using var services = Build();
        var rows = await Products(services);
        var first = rows[0].Item.Id;
        var second = rows[1].Item.Id;
        var before = (await Query<GetStockThresholdQuery, StockThresholdDto>(services, new(first))).Value;
        var rejected = await Command<SetGroupStockThresholdCommand, IReadOnlyList<StockThresholdDto>>(services,
            new([new(first, 0, false), new(second, -1, true)]));
        Assert.Equal(2, rejected.Line);
        Assert.Null(rejected.Value);
        Assert.Equal(before, (await Query<GetStockThresholdQuery, StockThresholdDto>(services, new(first))).Value);
        var command = new SetGroupStockThresholdCommand([new(first, 0, false), new(second, 3, true)]);
        var applied = await Command<SetGroupStockThresholdCommand, IReadOnlyList<StockThresholdDto>>(services, command);
        Assert.Null(applied.Error);
        Assert.Equal(2, applied.Value!.Count);
        Assert.Equal(0m, applied.Value[0].CustomQuantity);
        Assert.False(applied.Value[0].IsEnabled);
        var retry = await Command<SetGroupStockThresholdCommand, IReadOnlyList<StockThresholdDto>>(services, command);
        Assert.Equal(applied.Value.ToArray(), retry.Value!.ToArray());
    }

    [Fact]
    public async Task GroupLifecycleRollsBackEarlierActivationWhenLaterCodeConflicts()
    {
        using var services = Build();
        var repository = services.GetRequiredService<IInventoryRepository>();
        var rows = await Products(services);
        var first = rows[0].Item.Id;
        var second = rows[1].Item.Id;
        await Command<SetCatalogItemActiveCommand, CatalogItemDto>(services, new(second, false));
        var conflict = await repository.WriteAsync(state =>
        {
            var archived = state.Catalog.Items.Single(item => item.Id == second);
            var categories = CatalogCategoryTree.CreateDefault();
            var category = categories.Categories.Single(item => item.Title == "شیشه");
            var item = CatalogItemPolicy.Create("شیشه آزمایشی", category.Id, categories,
                CatalogItemSpecification.Bottle(75), Money.FromRials(1000), state.Catalog.Items);
            Assert.Equal(archived.Code, item.Code);
            return (state with { Catalog = state.Catalog with { Items = state.Catalog.Items.Add(item) } }, item.Id);
        }, CancellationToken.None);
        await Command<SetCatalogItemActiveCommand, CatalogItemDto>(services, new(first, false));
        var before = (await Query<GetStockThresholdQuery, StockThresholdDto>(services, new(first))).Value;
        var command = new SetGroupCatalogItemsActiveCommand([new(first, true), new(second, true)]);
        var rejected = await Command<SetGroupCatalogItemsActiveCommand, IReadOnlyList<CatalogItemDto>>(services, command);
        Assert.Equal(2, rejected.Line);
        Assert.Equal("CATALOG_CODE_IN_USE", rejected.Error?.Code);
        Assert.Null(rejected.Value);
        Assert.Equal(before, (await Query<GetStockThresholdQuery, StockThresholdDto>(services, new(first))).Value);
        Assert.False((await Query<GetStockThresholdQuery, StockThresholdDto>(services, new(second))).Value!.IsProductActive);
        var corrected = new SetGroupCatalogItemsActiveCommand([new(first, true), new(second, true), new(conflict, false)]);
        var applied = await Command<SetGroupCatalogItemsActiveCommand, IReadOnlyList<CatalogItemDto>>(services, corrected);
        Assert.Null(applied.Error);
        Assert.Equal(new[] { true, true, false }, applied.Value!.Select(item => item.IsActive).ToArray());
        var retry = await Command<SetGroupCatalogItemsActiveCommand, IReadOnlyList<CatalogItemDto>>(services, corrected);
        Assert.Equal(applied.Value!.ToArray(), retry.Value!.ToArray());
    }
    [Fact]
    public async Task HubCountsAndDetailsAreDisjointAndFollowChangesToStockAndLifecycle()
    {
        using var services = Build();
        var rows = await Products(services);
        var bottle = rows.Single(row => row.Item.Category == "شیشه");
        var warehouse = (await Query<GetWarehousesQuery, IReadOnlyList<WarehouseDto>>(services, new())).Value!.Single(row => row.IsDefault);
        var first = (await Query<GetInventoryAlertSummaryQuery, InventoryAlertSummaryDto>(services, new())).Value!;
        Assert.Equal(2, first.LowStockCount);
        Assert.Equal(0, first.OutOfStockCount);
        var low = (await Query<GetInventoryAlertProductsQuery, PagedResult<InventoryAlertProductDto>>(services, new(InventoryAlertKind.LowStock, PageSize: 1))).Value!;
        Assert.Equal(first.LowStockCount, low.TotalCount);
        await PostLoss(services, bottle.Item.Id, warehouse.Id, bottle.Quantity);
        var zero = (await Query<GetInventoryAlertProductsQuery, PagedResult<InventoryAlertProductDto>>(services, new(InventoryAlertKind.OutOfStock))).Value!;
        var row = Assert.Single(zero.Items);
        Assert.Equal(bottle.Item.Id, row.Item.Id);
        Assert.Equal(30m, row.VolumeMl);
        Assert.Equal("شیشه", row.CategoryPath);
        Assert.Equal(0m, row.TotalQuantity);
        Assert.Equal(1, (await Query<GetInventoryAlertSummaryQuery, InventoryAlertSummaryDto>(services, new())).Value!.OutOfStockCount);
        Assert.Null((await Command<SetStockThresholdCommand, StockThresholdDto>(services, new(bottle.Item.Id, 0, false))).Error);
        Assert.Equal(1, (await Query<GetInventoryAlertSummaryQuery, InventoryAlertSummaryDto>(services, new())).Value!.OutOfStockCount);
        Assert.Null((await Command<SetCatalogItemActiveCommand, CatalogItemDto>(services, new(bottle.Item.Id, false))).Error);
        Assert.Equal(0, (await Query<GetInventoryAlertSummaryQuery, InventoryAlertSummaryDto>(services, new())).Value!.OutOfStockCount);
        Assert.Null((await Command<SetCatalogItemActiveCommand, CatalogItemDto>(services, new(bottle.Item.Id, true))).Error);
        var settings = (await Query<GetStockThresholdQuery, StockThresholdDto>(services, new(bottle.Item.Id))).Value!;
        Assert.False(settings.IsEnabled);
        Assert.Equal(0m, settings.CustomQuantity);
        Assert.Equal(1, (await Query<GetInventoryAlertSummaryQuery, InventoryAlertSummaryDto>(services, new())).Value!.OutOfStockCount);
    }

    [Fact]
    public async Task CombinedAlertsKeepAggregateMembershipAcrossWarehouseSelectionsAndPages()
    {
        using var services = Build();
        var products = await Products(services);
        var bottle = products.Single(row => row.Item.Category == "شیشه");
        var zero = products.First(row => row.Item.Id != bottle.Item.Id);
        var warehouses = (await Query<GetWarehousesQuery, IReadOnlyList<WarehouseDto>>(services, new())).Value!;
        var source = warehouses.Single(row => row.IsDefault);
        var destination = warehouses.First(row => !row.IsDefault);
        await PostLoss(services, bottle.Item.Id, source.Id, bottle.Quantity - 8);
        await PostLoss(services, zero.Item.Id, source.Id, zero.Quantity);
        Assert.Null((await Command<SetStockThresholdCommand, StockThresholdDto>(services, new(bottle.Item.Id, 10, true))).Error);
        Assert.Null((await Command<SetStockThresholdCommand, StockThresholdDto>(services, new(zero.Item.Id, null, false))).Error);
        var document = Guid.NewGuid();
        Assert.Null((await Command<SaveGroupTransferDraftCommand, StockDocumentDto>(services,
            new(document, source.Id, destination.Id, [new(bottle.Item.Id, 5)]))).Error);
        Assert.Null((await Command<PostStockDocumentCommand, StockDocumentDto>(services, new(document))).Error);

        var summary = (await Query<GetInventoryAlertSummaryQuery, InventoryAlertSummaryDto>(services, new())).Value!;
        var all = (await Query<GetInventoryAlertProductsQuery, PagedResult<InventoryAlertProductDto>>(services, new())).Value!;
        Assert.Equal(summary.LowStockCount + summary.OutOfStockCount, summary.NeedsAttentionCount);
        Assert.Equal(summary.NeedsAttentionCount, all.TotalCount);
        Assert.Equal(all.TotalCount, all.Items.Select(row => row.Item.Id).Distinct().Count());
        Assert.Equal(InventoryAlertKind.OutOfStock, all.Items.Single(row => row.Item.Id == zero.Item.Id).AlertKind);
        var bottleAlert = all.Items.Single(row => row.Item.Id == bottle.Item.Id);
        Assert.Equal(8m, bottleAlert.TotalQuantity);
        Assert.Equal(10m, bottleAlert.EffectiveThreshold);
        Assert.Equal(InventoryAlertKind.LowStock, bottleAlert.AlertKind);
        Assert.Equal(warehouses.Count, bottleAlert.WarehouseBalances.Length);
        Assert.Equal(8m, bottleAlert.WarehouseBalances.Sum(balance => balance.Quantity));
        foreach (var (warehouse, expected) in new[] { (source, 3m), (destination, 5m) })
        {
            var selected = (await Query<GetInventoryAlertProductsQuery, PagedResult<InventoryAlertProductDto>>(services, new(WarehouseId: warehouse.Id))).Value!;
            Assert.Equal(all.Items.Select(row => row.Item.Id), selected.Items.Select(row => row.Item.Id));
            var row = selected.Items.Single(row => row.Item.Id == bottle.Item.Id);
            Assert.Equal(8m, row.TotalQuantity);
            Assert.Equal(bottleAlert.EffectiveThreshold, row.EffectiveThreshold);
            Assert.Equal(new InventoryAlertWarehouseBalanceDto(warehouse.Id, warehouse.Name, expected), Assert.Single(row.WarehouseBalances));
            Assert.Equal(0m, Assert.Single(selected.Items.Single(item => item.Item.Id == zero.Item.Id).WarehouseBalances).Quantity);
        }
        var category = (await Query<GetInventoryAlertProductsQuery, PagedResult<InventoryAlertProductDto>>(services, new(CategoryId: bottle.Item.CategoryId))).Value!;
        Assert.Equal(bottle.Item.Id, Assert.Single(category.Items).Item.Id);
        for (var page = 1; page <= all.TotalCount; page++)
        {
            var paged = (await Query<GetInventoryAlertProductsQuery, PagedResult<InventoryAlertProductDto>>(services, new(PageNumber: page, PageSize: 1))).Value!;
            Assert.Equal(all.TotalCount, paged.TotalCount);
            Assert.Equal(all.Items[page - 1].Item.Id, Assert.Single(paged.Items).Item.Id);
        }
        var invalid = await Query<GetInventoryAlertProductsQuery, PagedResult<InventoryAlertProductDto>>(services, new(WarehouseId: Guid.NewGuid()));
        Assert.Null(invalid.Value);
        Assert.Equal("INV.WAREHOUSE_NOT_FOUND", invalid.Error?.Code);
        using var unavailable = Build(false);
        var failed = await Query<GetInventoryAlertProductsQuery, PagedResult<InventoryAlertProductDto>>(unavailable, new());
        Assert.Null(failed.Value);
        Assert.Equal("INV.CATALOG_UNAVAILABLE", failed.Error?.Code);
    }

    [Fact]
    public async Task GroupTransferRollsBackAndRetryPostsOnceEvenForArchivedItem()
    {
        using var services = Build();
        var rows = await Products(services);
        var first = rows[0]; var second = rows[1];
        var warehouses = (await Query<GetWarehousesQuery, IReadOnlyList<WarehouseDto>>(services, new())).Value!;
        var source = warehouses.Single(row => row.IsDefault);
        var destination = warehouses.First(row => !row.IsDefault);
        Assert.Null((await Command<SetCatalogItemActiveCommand, CatalogItemDto>(services, new(first.Item.Id, false))).Error);
        var document = Guid.NewGuid();
        Assert.Null((await Command<SaveGroupTransferDraftCommand, StockDocumentDto>(services, new(document, source.Id, destination.Id,
            [new(first.Item.Id, 1), new(second.Item.Id, second.Quantity + 1)]))).Error);
        var rejected = await Command<PostStockDocumentCommand, StockDocumentDto>(services, new(document));
        Assert.Equal(2, rejected.Line);
        Assert.NotNull(rejected.Error);
        Assert.Equal(0m, await Balance(services, first.Item.Id, destination.Id));
        Assert.Null((await Command<SaveGroupTransferDraftCommand, StockDocumentDto>(services, new(document, source.Id, destination.Id,
            [new(first.Item.Id, 1), new(second.Item.Id, 1)]))).Error);
        var posted = await Command<PostStockDocumentCommand, StockDocumentDto>(services, new(document));
        Assert.Null(posted.Error);
        var retry = await Command<PostStockDocumentCommand, StockDocumentDto>(services, new(document));
        Assert.Equal(posted.Value!.MovementIds, retry.Value!.MovementIds);
        Assert.Equal(1m, await Balance(services, first.Item.Id, destination.Id));
        await PostLoss(services, first.Item.Id, destination.Id, 1);
        Assert.Equal(0m, await Balance(services, first.Item.Id, destination.Id));
    }

    [Fact]
    public async Task DefaultChangesRespectCustomSettingsAndUnavailableCatalogIsNotZero()
    {
        using var services = Build();
        var bottle = (await Products(services)).Single(row => row.Item.Category == "شیشه");
        var id = bottle.Item.Id;
        Assert.Equal(10m, (await Query<GetStockThresholdQuery, StockThresholdDto>(services, new(id))).Value!.EffectiveQuantity);
        Assert.Null((await Command<SetStockThresholdCommand, StockThresholdDto>(services, new(id, 4, true))).Error);
        Assert.Null((await Command<SetCategoryStockThresholdDefaultCommand, CategoryStockThresholdDefaultDto>(services, new(bottle.Item.CategoryId, StockUnit.Counted, 40))).Error);
        Assert.Equal(4m, (await Query<GetStockThresholdQuery, StockThresholdDto>(services, new(id))).Value!.EffectiveQuantity);
        var reset = await Command<SetStockThresholdCommand, StockThresholdDto>(services, new(id, null, true));
        Assert.Equal(40m, reset.Value!.EffectiveQuantity);
        Assert.True(reset.Value.IsLowStock);
        using var unavailable = Build(false);
        var result = await Query<GetInventoryAlertSummaryQuery, InventoryAlertSummaryDto>(unavailable, new());
        Assert.Null(result.Value);
        Assert.Equal("INV.CATALOG_UNAVAILABLE", result.Error?.Code);
    }

    private static ServiceProvider Build(bool available = true) => new ServiceCollection()
        .AddChabokyaarApplication().AddChabokyaarInMemoryFakes(new InMemoryInventoryOptions(true, available)).BuildServiceProvider();

    private static async Task<IReadOnlyList<StoreInventoryProductDto>> Products(IServiceProvider services) =>
        (await services.GetRequiredService<IQueryHandler<GetStoreInventoryProductsQuery, PagedResult<StoreInventoryProductDto>>>().HandleAsync(new())).Items;

    private static async Task<decimal> Balance(IServiceProvider services, Guid product, Guid warehouse) =>
        (await Query<GetInventoryBalancesQuery, PagedResult<InventoryBalanceDto>>(services, new(warehouse, product))).Value!.Items.SingleOrDefault()?.Quantity ?? 0;

    private static async Task PostLoss(IServiceProvider services, Guid product, Guid warehouse, decimal quantity)
    {
        var id = Guid.NewGuid();
        Assert.Null((await Command<SaveStockDraftCommand, StockDocumentDto>(services, new(id, StockOperation.Loss,
            [new(product, quantity, warehouse, LossReason: StockLossReason.Waste)]))).Error);
        Assert.Null((await Command<PostStockDocumentCommand, StockDocumentDto>(services, new(id))).Error);
    }

    private static Task<InventoryResult<T>> Query<TQuery, T>(IServiceProvider services, TQuery query) =>
        services.GetRequiredService<IQueryHandler<TQuery, InventoryResult<T>>>().HandleAsync(query);

    private static Task<InventoryResult<T>> Command<TCommand, T>(IServiceProvider services, TCommand command) =>
        services.GetRequiredService<ICommandHandler<TCommand, InventoryResult<T>>>().HandleAsync(command);
}
