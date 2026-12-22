using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Catalog.Commands;
using Chabokyaar.Application.Modules.Catalog.DTOs;
using Chabokyaar.Application.Modules.Inventory.Commands;
using Chabokyaar.Application.Modules.Inventory.DTOs;
using Chabokyaar.Application.Modules.Inventory.Fakes;
using Chabokyaar.Application.Modules.Inventory.Queries;
using Core.Inventory.Enums;
using Microsoft.Extensions.DependencyInjection;

namespace Chabokyaar.Application.UnitTests.Inventory;

public sealed class StockAlertWorkflowTests
{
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
