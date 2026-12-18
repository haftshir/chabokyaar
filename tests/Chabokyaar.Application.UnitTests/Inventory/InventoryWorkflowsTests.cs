using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.Inventory.Commands;
using Chabokyaar.Application.Modules.Inventory.DTOs;
using Chabokyaar.Application.Modules.Inventory.Ports;
using Chabokyaar.Application.Modules.Inventory.Queries;
using Chabokyaar.Application.Modules.Platform.DTOs;
using Chabokyaar.Application.Modules.Platform.Fakes;
using Chabokyaar.Application.Modules.Platform.Ports;
using Core.Inventory.Enums;
using Microsoft.Extensions.DependencyInjection;

namespace Chabokyaar.Application.UnitTests.Inventory;

public sealed class InventoryWorkflowsTests
{
    private static readonly Guid Product = new("8919b8c4-6914-486d-aefa-6f806ce76e02");
    private static readonly Guid Unpriced = new("8919b8c4-6914-486d-aefa-6f806ce76e05");

    [Fact]
    public async Task PlatformSetupStoresBothDefaultsAndRetryDoesNotDuplicateWarehouses()
    {
        using var services = Build();
        var platform = services.GetRequiredService<IInventoryOnboardingPort>();
        var operationId = Guid.NewGuid();
        var command = new WarehouseSetupInputDto(false, Warehouses: [new("مرکزی"), new("ویترین")],
            GeneralIndex: 1, PurchaseIndex: 0);
        Assert.Null(await platform.SetupWarehousesAsync(operationId, command, default));
        Assert.Null(await platform.SetupWarehousesAsync(operationId, command, default));

        var warehouses = (await Query<GetWarehousesQuery, IReadOnlyList<WarehouseDto>>(services, new())).Value!;
        var defaults = (await Query<GetWarehouseDefaultsQuery, WarehouseDefaultsDto>(services, new())).Value!;
        var central = Assert.Single(warehouses, row => row.Name == "مرکزی");
        var display = Assert.Single(warehouses, row => row.Name == "ویترین");
        Assert.Equal(2, warehouses.Select(row => row.Code).Distinct().Count());
        Assert.Equal(central.Id, defaults.PurchaseId);
        Assert.Equal(display.Id, defaults.GeneralId);
        Assert.True(display.IsDefault);
    }

    [Fact]
    public async Task InvalidLineRollsBackEntireDocumentAndConcurrentRetryPostsOnce()
    {
        using var services = Build();
        var (display, main) = await Setup(services);
        await Post(services, StockOperation.Opening, new(Product, 3, display, UnitCostTomans: 100),
            new(Product, 10, main, UnitCostTomans: 100));
        var id = Guid.NewGuid();
        await Save(services, id, StockOperation.Sale, new(Product, 1, display), new(Product, 4, display));
        var rejected = await Command<PostStockDocumentCommand, StockDocumentDto>(services, new(id));
        Assert.Equal(2, rejected.Line);
        Assert.NotNull(rejected.Error);
        Assert.Equal(3, await Balance(services, display));
        await Save(services, id, StockOperation.Sale, new(Product, 1, display), new(Product, 1, display));
        var attempts = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ => Task.Run(
            () => Command<PostStockDocumentCommand, StockDocumentDto>(services, new(id)))));
        Assert.All(attempts, attempt => Assert.Null(attempt.Error));
        Assert.Equal(attempts[0].Value!.MovementIds, attempts[1].Value!.MovementIds);
        Assert.Equal(1, await Balance(services, display));
        Assert.Equal(10, await Balance(services, main));
    }

    [Fact]
    public async Task CountResumesAndAppliesOnlySubsequentMovementsForItsWarehouse()
    {
        using var services = Build();
        var (display, main) = await Setup(services);
        await Post(services, StockOperation.Opening,
            new(Product, 12, display, UnitCostTomans: 100), new(Product, 20, main, UnitCostTomans: 100));
        var count = Guid.NewGuid();
        Assert.Null((await Command<StartCountCommand, CountDocumentDto>(services, new(count, display))).Error);
        Assert.Null((await Command<SaveCountLineCommand, CountDocumentDto>(services, new(count, new(Product, 10)))).Error);
        await Post(services, StockOperation.Sale, new StockLineInputDto(Product, 2, display));
        await Post(services, StockOperation.Purchase, new StockLineInputDto(Product, 4, display, UnitCostTomans: 100));
        await Post(services, StockOperation.Transfer, new(Product, 2, main, display), new(Product, 3, display, main));
        await Post(services, StockOperation.Sale, new StockLineInputDto(Product, 1, main));

        var review = await Query<ReviewCountQuery, Common.PagedResult<CountReviewRowDto>>(services, new(count));
        var row = Assert.Single(review.Value!.Items);
        Assert.Equal(11, row.Effective);
        Assert.Equal(13, row.Recorded);
        Assert.True(row.RequiresReason);
        Assert.Equal("INV.REASON_REQUIRED", (await Command<PostCountCommand, CountDocumentDto>(services, new(count))).Error?.Code);
        Assert.Equal(13, await Balance(services, display));
        Assert.Null((await Command<SaveCountLineCommand, CountDocumentDto>(services,
            new(count, new(Product, 10, "شکستگی")))).Error);
        var posted = (await Command<PostCountCommand, CountDocumentDto>(services, new(count))).Value!;
        var line = Assert.Single(posted.Lines);
        Assert.Equal("شکستگی", line.Input.ShortageReason);
        Assert.NotNull(line.MovementId);
        Assert.Equal(11, await Balance(services, display));
    }

    [Fact]
    public async Task CountSurplusUsesExistingCostAndOnlyAsksForUnknownCost()
    {
        using var services = Build();
        var (display, _) = await Setup(services);
        await Post(services, StockOperation.Opening, new StockLineInputDto(Product, 10, display, UnitCostTomans: 100));
        var count = Guid.NewGuid();
        await Command<StartCountCommand, CountDocumentDto>(services, new(count, display));
        await Command<SaveCountLineCommand, CountDocumentDto>(services, new(count, new(Product, 12, SurplusUnitCostTomans: 900)));
        await Command<SaveCountLineCommand, CountDocumentDto>(services, new(count, new(Unpriced, 5)));
        var rejected = await Command<PostCountCommand, CountDocumentDto>(services, new(count));
        Assert.Equal("INV.COST_REQUIRED", rejected.Error?.Code);
        Assert.Equal(10, await Balance(services, display));
        await Command<SaveCountLineCommand, CountDocumentDto>(services, new(count, new(Unpriced, 5, SurplusUnitCostTomans: 25)));
        Assert.Null((await Command<PostCountCommand, CountDocumentDto>(services, new(count))).Error);

        var balances = (await Query<GetInventoryBalancesQuery, Common.PagedResult<InventoryBalanceDto>>(services, new(display))).Value!;
        Assert.Contains(balances.Items, row => row.ProductId == Product && row.Quantity == 12 && row.AverageUnitCostTomans == 100);
        Assert.Contains(balances.Items, row => row.ProductId == Unpriced && row.Quantity == 5 && row.AverageUnitCostTomans == 25);
        var report = (await Query<GetReplacementReportQuery, ReplacementReportDto>(services, new(display))).Value!;
        Assert.Equal(2, report.ProductTypes);
        Assert.Equal(12m * 270000, report.PricedValueTomans);
        Assert.Contains(Unpriced, report.UnpricedProducts);
    }

    [Fact]
    public async Task ReturnReplaysPurchaseButKeepsHistoricalSaleCostAndPublicMovementId()
    {
        using var services = Build();
        var (display, _) = await Setup(services);
        await Post(services, StockOperation.Opening, new StockLineInputDto(Product, 10, display, UnitCostTomans: 100));
        var purchase = await Post(services, StockOperation.Purchase, new StockLineInputDto(Product, 10, display, UnitCostTomans: 200));
        var sale = await Post(services, StockOperation.Sale, new StockLineInputDto(Product, 2, display));
        await Post(services, StockOperation.Reverse,
            new StockLineInputDto(Product, 5, OriginalMovementId: purchase.MovementIds[0]));
        var moves = (await Query<GetStockMovementsQuery, Common.PagedResult<MovementDto>>(services, new(Product))).Value!.Items;
        Assert.Equal(150m, Assert.Single(moves, row => row.Id == sale.MovementIds[0]).UnitCostTomans);
        Assert.Equal(StockReversalStatus.Partial, Assert.Single(moves, row => row.Id == purchase.MovementIds[0]).ReversalStatus);
        Assert.Contains(moves, row => row.ReversesMovementId == purchase.MovementIds[0]);
    }

    [Fact]
    public async Task UnavailableCatalogIsReportedSeparatelyFromMissingPrices()
    {
        using var services = Build(new() { CatalogAvailable = false });
        var result = await Query<GetReplacementReportQuery, ReplacementReportDto>(services, new());
        Assert.Equal("INV.CATALOG_UNAVAILABLE", result.Error?.Code);
        Assert.Null(result.Value);
    }

    private static ServiceProvider Build(InMemoryPlatformOptions? options = null) => new ServiceCollection()
        .AddChabokyaarApplication().AddChabokyaarInMemoryFakes(options ?? new()).BuildServiceProvider();

    private static async Task<(Guid Display, Guid Main)> Setup(ServiceProvider services)
    {
        var result = await Command<SetupWarehousesCommand, WarehouseDefaultsDto>(services,
            new(Guid.NewGuid(), [new("ویترین"), new("مرکزی")], 0, 1));
        Assert.Null(result.Error);
        return (result.Value!.GeneralId!.Value, result.Value.PurchaseId!.Value);
    }

    private static async Task<decimal> Balance(ServiceProvider services, Guid warehouse)
    {
        var result = await Query<GetInventoryBalancesQuery, Common.PagedResult<InventoryBalanceDto>>(services, new(warehouse, Product));
        return Assert.Single(result.Value!.Items).Quantity;
    }

    private static async Task<StockDocumentDto> Post(ServiceProvider services, StockOperation operation, params StockLineInputDto[] lines)
    {
        var id = Guid.NewGuid();
        await Save(services, id, operation, lines);
        var result = await Command<PostStockDocumentCommand, StockDocumentDto>(services, new(id));
        Assert.Null(result.Error);
        return result.Value!;
    }

    private static async Task Save(ServiceProvider services, Guid id, StockOperation operation, params StockLineInputDto[] lines) =>
        Assert.Null((await Command<SaveStockDraftCommand, StockDocumentDto>(services, new(id, operation, [.. lines]))).Error);

    private static Task<InventoryResult<TResult>> Command<TCommand, TResult>(ServiceProvider services, TCommand command) =>
        services.GetRequiredService<ICommandHandler<TCommand, InventoryResult<TResult>>>().HandleAsync(command);

    private static Task<InventoryResult<TResult>> Query<TQuery, TResult>(ServiceProvider services, TQuery query) =>
        services.GetRequiredService<IQueryHandler<TQuery, InventoryResult<TResult>>>().HandleAsync(query);
}
