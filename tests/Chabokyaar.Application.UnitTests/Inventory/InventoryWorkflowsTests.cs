using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.Inventory.Commands;
using Chabokyaar.Application.Modules.Inventory.DTOs;
using Chabokyaar.Application.Modules.Inventory.Fakes;
using Chabokyaar.Application.Modules.Inventory.Ports;
using Chabokyaar.Application.Modules.Inventory.Queries;
using Core.Inventory.Enums;
using Microsoft.Extensions.DependencyInjection;

namespace Chabokyaar.Application.UnitTests.Inventory;

public sealed class InventoryWorkflowsTests
{
    private static readonly Guid Product = new("8919b8c4-6914-486d-aefa-6f806ce76e02");
    private static readonly Guid Unpriced = new("8919b8c4-6914-486d-aefa-6f806ce76e05");
    private static readonly Guid Essence = new("8919b8c4-6914-486d-aefa-6f806ce76e01");
    private static readonly Guid Bottle = new("8919b8c4-6914-486d-aefa-6f806ce76e03");

    [Fact]
    public async Task ReplacementDashboardTotalsUnitsAndSeparatesEssenceFromOtherLiquids()
    {
        using var services = Build();
        var (display, main) = await Setup(services);
        await Post(services, StockOperation.Opening,
            new(Product, 10, display, UnitCostTomans: 100),
            new(Bottle, 10, display, UnitCostTomans: 100),
            new(Essence, 50, display, UnitCostTomans: 100),
            new(Unpriced, 20, display, UnitCostTomans: 100),
            new(Product, 5, main, UnitCostTomans: 100),
            new(Essence, 30, main, UnitCostTomans: 100));

        var report = (await Query<GetReplacementDashboardQuery, ReplacementDashboardDto>(services, new())).Value!;
        var displayReport = Assert.Single(report.Warehouses, warehouse => warehouse.WarehouseId == display);
        var mainReport = Assert.Single(report.Warehouses, warehouse => warehouse.WarehouseId == main);
        Assert.Equal(4, report.ProductTypes);
        Assert.Equal(25, report.CountedQuantity);
        Assert.Equal(100, report.LiquidMilliliters);
        Assert.Equal(20, displayReport.CountedQuantity);
        Assert.Equal(50, displayReport.EssenceMilliliters);
        Assert.Equal(30, mainReport.EssenceMilliliters);
        Assert.Equal(3_720_000m, displayReport.ReplacementValueTomans);
        Assert.Equal(4_650_000m, displayReport.EstimatedSaleValueTomans);
        Assert.Equal(5_490_000m, report.ReplacementValueTomans);
        Assert.Equal(1, report.UnpricedProductCount);
        Assert.Equal(1, displayReport.UnpricedProductCount);
    }

    [Fact]
    public async Task ReplacementDashboardReportsUnavailableCatalog()
    {
        using var services = Build(new() { CatalogAvailable = false });
        var result = await Query<GetReplacementDashboardQuery, ReplacementDashboardDto>(services, new());
        Assert.Equal("INV.CATALOG_UNAVAILABLE", result.Error?.Code);
        Assert.Null(result.Value);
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

    private static ServiceProvider Build(InMemoryInventoryOptions? options = null) => new ServiceCollection()
        .AddSingleton<IInventoryCatalogReader, InMemoryInventoryCatalogReader>()
        .AddChabokyaarApplication().AddChabokyaarInMemoryFakes(options ?? new()).BuildServiceProvider();

    private static async Task<(Guid Display, Guid Main)> Setup(ServiceProvider services)
    {
        var result = await Command<SetupWarehousesCommand, WarehouseDefaultsDto>(services,
            new(Guid.NewGuid(), [new("ویترین", Code: "WH-001"), new("مرکزی", Code: "WH-002")], 0, 1));
        Assert.Null(result.Error);
        return (result.Value!.GeneralId!.Value, result.Value.PurchaseId!.Value);
    }

    [Fact]
    public async Task WarehouseCodesAreRequiredAndUnique()
    {
        using var services = Build();
        var missing = await Command<SetupWarehousesCommand, WarehouseDefaultsDto>(services,
            new(Guid.NewGuid(), [new("ویترین")], 0, 0));
        Assert.Equal("INV.WAREHOUSE_CODE_REQUIRED", missing.Error?.Code);

        var duplicate = await Command<SetupWarehousesCommand, WarehouseDefaultsDto>(services,
            new(Guid.NewGuid(), [new("ویترین", Code: "WH-001"), new("مرکزی", Code: "wh-001")], 0, 1));
        Assert.Equal("INV.WAREHOUSE_CODE_DUPLICATE", duplicate.Error?.Code);
    }

    private static async Task<decimal> Balance(ServiceProvider services, Guid warehouse)
    {
        var result = await Query<GetInventoryBalancesQuery, Common.PagedResult<InventoryBalanceDto>>(services, new(warehouse, Product));
        return Assert.Single(result.Value!.Items).Quantity;
    }

    [Fact]
    public async Task WarehouseLifecyclePreservesHistoryAndRejectsInactiveDestinations()
    {
        using var services = Build();
        var (display, main) = await Setup(services);
        var created = await Task.WhenAll(Enumerable.Range(0, 8).Select(index => Task.Run(() =>
            Command<SaveWarehouseCommand, WarehouseDto>(services, new(new($"انبار {index}"))))));
        Assert.All(created, result => Assert.Null(result.Error));
        Assert.Equal(8, created.Select(result => result.Value!.Code).Distinct().Count());
        var warehouse = created[0].Value!;
        var id = warehouse.Id;
        Task<InventoryResult<WarehouseDto>> Toggle(Guid target, bool active) =>
            Command<SaveWarehouseCommand, WarehouseDto>(services, new(new("انبار ویرایش", Code: "ignored"), target, active));
        Assert.Equal("INV.WAREHOUSE_DEFAULT", (await Toggle(display, false)).Error?.Code);
        Assert.Equal("INV.WAREHOUSE_DEFAULT", (await Toggle(main, false)).Error?.Code);
        await Post(services, StockOperation.Opening, new StockLineInputDto(Product, 5, id, UnitCostTomans: 100));
        Assert.Equal("INV.WAREHOUSE_HAS_STOCK", (await Toggle(id, false)).Error?.Code);
        await Post(services, StockOperation.Transfer, new StockLineInputDto(Product, 5, id, main));
        var oldDraft = Guid.NewGuid();
        await Save(services, oldDraft, StockOperation.Transfer, new StockLineInputDto(Product, 1, main, id));
        var inactive = await Toggle(id, false);
        Assert.Null(inactive.Error);
        Assert.False(inactive.Value!.IsActive);
        Assert.Equal(warehouse.Code, inactive.Value.Code);
        Assert.Equal("INV.WAREHOUSE_INACTIVE", (await Command<PostStockDocumentCommand, StockDocumentDto>(services, new(oldDraft))).Error?.Code);
        Assert.Equal("INV.WAREHOUSE_INACTIVE", (await Command<SetWarehouseDefaultsCommand, WarehouseDefaultsDto>(services, new(id, main))).Error?.Code);
        Assert.Equal("INV.WAREHOUSE_INACTIVE", (await Command<StartCountCommand, CountDocumentDto>(services, new(Guid.NewGuid(), id))).Error?.Code);
        Assert.Equal(0, await Balance(services, id));
        var history = await Query<GetStockMovementsQuery, Common.PagedResult<MovementDto>>(services, new(Product, id));
        Assert.Equal(2, history.Value!.TotalCount);
        var active = await Query<GetWarehousesQuery, IReadOnlyList<WarehouseDto>>(services, new(true));
        Assert.DoesNotContain(active.Value!, item => item.Id == id);
        Assert.True((await Toggle(id, true)).Value!.IsActive);
        var count = Guid.NewGuid();
        Assert.Null((await Command<StartCountCommand, CountDocumentDto>(services, new(count, id))).Error);
        Assert.Equal("INV.WAREHOUSE_OPEN_COUNT", (await Toggle(id, false)).Error?.Code);
        Assert.Null((await Command<PostCountCommand, CountDocumentDto>(services, new(count))).Error);
        Assert.False((await Toggle(id, false)).Value!.IsActive);
    }

    [Fact]
    public async Task CountSearchSummaryAndFillPreserveExplicitZeroAndFractionalCounts()
    {
        using var services = Build();
        var (display, _) = await Setup(services);
        await Post(services, StockOperation.Opening, new(Product, 5, display, UnitCostTomans: 100),
            new(Unpriced, 2.125m, display, UnitCostTomans: 100));
        var count = Guid.NewGuid();
        await Command<StartCountCommand, CountDocumentDto>(services, new(count, display));
        await Command<SaveCountLineCommand, CountDocumentDto>(services, new(count, new(Product, 0, "کسری")));
        var filtered = await Query<ReviewCountQuery, Common.PagedResult<CountReviewRowDto>>(services, new(count, 1, 1, "فیکساتور"));
        Assert.Equal(Unpriced, Assert.Single(filtered.Value!.Items).ProductId);
        var summary = await Query<GetCountSummaryQuery, CountSummaryDto>(services, new(count));
        Assert.Equal(new CountSummaryDto(2, 1, 1, 1, 0, 0), summary.Value);
        var filled = await Command<FillUncountedPageCommand, CountDocumentDto>(services, new(count, [Product, Unpriced]));
        Assert.Equal(0, filled.Value!.Lines.Single(line => line.Input.ProductId == Product).Input.Quantity);
        Assert.Equal(2.125m, filled.Value.Lines.Single(line => line.Input.ProductId == Unpriced).Input.Quantity);
        var final = await Command<PostCountCommand, CountDocumentDto>(services, new(count));
        Assert.Null(final.Error);
        Assert.Single(final.Value!.Lines.Where(line => line.MovementId is not null));
        Assert.Equal(final.Value, (await Command<PostCountCommand, CountDocumentDto>(services, new(count))).Value);
    }

    [Fact]
    public async Task KardexFiltersAndPagesPreserveHistoricalBalanceAndStableOrder()
    {
        using var services = Build();
        var (display, main) = await Setup(services);
        await Post(services, StockOperation.Opening, new StockLineInputDto(Product, 10, display, UnitCostTomans: 100));
        var sale = await Post(services, StockOperation.Sale, new StockLineInputDto(Product, 3, display));
        await Post(services, StockOperation.Purchase, new StockLineInputDto(Product, 5, display, UnitCostTomans: 100));
        await Post(services, StockOperation.Loss, new StockLineInputDto(Product, 1, display, LossReason: StockLossReason.Breakage));
        var all = (await Query<GetStockMovementsQuery, Common.PagedResult<MovementDto>>(services, new(Product, display))).Value!;
        Assert.Equal(new decimal[] { 11, 12, 7, 10 }, all.Items.Select(row => row.BalanceAfter));
        var filtered = (await Query<GetStockMovementsQuery, Common.PagedResult<MovementDto>>(services,
            new(Product, display, 1, 1, From: sale.PostedAt, To: sale.PostedAt, Kind: StockMovementKind.Sale))).Value!;
        Assert.Equal(1, filtered.TotalCount);
        Assert.Equal(7, Assert.Single(filtered.Items).BalanceAfter);
        var page = (await Query<GetStockMovementsQuery, Common.PagedResult<MovementDto>>(services, new(Product, display, 2, 2))).Value!;
        Assert.Equal(4, page.TotalCount);
        Assert.Equal(new decimal[] { 7, 10 }, page.Items.Select(row => row.BalanceAfter));
        Assert.Empty((await Query<GetStockMovementsQuery, Common.PagedResult<MovementDto>>(services, new(Product, main))).Value!.Items);
        Assert.NotNull((await Query<GetStockMovementsQuery, Common.PagedResult<MovementDto>>(services, new(Product, PageSize: 0))).Error);
    }

    [Fact]
    public async Task TransferReversalRevalidatesStockAndRemainingQuantityAndPostsOnce()
    {
        using var services = Build();
        var (display, main) = await Setup(services);
        var opening = await Post(services, StockOperation.Opening, new(Product, 10, display, UnitCostTomans: 100), new(Product, 2, main, UnitCostTomans: 100));
        var transfer = await Post(services, StockOperation.Transfer, new StockLineInputDto(Product, 4, display, main));
        var original = transfer.MovementIds[0];
        var displayRows = (await Query<GetStockMovementsQuery, Common.PagedResult<MovementDto>>(services, new(Product, display))).Value!.Items;
        var mainRows = (await Query<GetStockMovementsQuery, Common.PagedResult<MovementDto>>(services, new(Product, main))).Value!.Items;
        Assert.Equal(6, Assert.Single(displayRows, item => item.Id == original).BalanceAfter);
        Assert.Equal(6, Assert.Single(mainRows, item => item.Id == original).BalanceAfter);
        var id = Guid.NewGuid();
        Assert.NotNull((await Command<SaveTransferReversalDraftCommand, StockDocumentDto>(services, new(id, opening.MovementIds[0], 1))).Error);
        Assert.Null((await Command<SaveTransferReversalDraftCommand, StockDocumentDto>(services, new(id, original, 2))).Error);
        Assert.Equal(6, await Balance(services, main));
        await Post(services, StockOperation.Sale, new StockLineInputDto(Product, 5, main));
        Assert.NotNull((await Command<PostTransferReversalCommand, StockDocumentDto>(services, new(id))).Error);
        Assert.Equal(1, await Balance(services, main));
        await Post(services, StockOperation.Purchase, new StockLineInputDto(Product, 5, main, UnitCostTomans: 100));
        var posted = (await Command<PostTransferReversalCommand, StockDocumentDto>(services, new(id))).Value!;
        Assert.Equal(posted, (await Command<PostTransferReversalCommand, StockDocumentDto>(services, new(id))).Value);
        Assert.Equal(8, await Balance(services, display));
        Assert.Equal(4, await Balance(services, main));
        var rows = (await Query<GetStockMovementsQuery, Common.PagedResult<MovementDto>>(services, new(Product))).Value!.Items;
        var row = Assert.Single(rows, item => item.Id == original);
        Assert.Equal(12, row.BalanceAfter);
        Assert.Equal(2, row.RemainingTransferReversalQuantity);
        Assert.Equal(StockReversalStatus.Partial, row.ReversalStatus);
        Assert.NotNull((await Command<SaveTransferReversalDraftCommand, StockDocumentDto>(services, new(Guid.NewGuid(), posted.MovementIds[0], 1))).Error);
        Assert.NotNull((await Command<SaveTransferReversalDraftCommand, StockDocumentDto>(services, new(Guid.NewGuid(), original, 3))).Error);
        var second = Guid.NewGuid();
        Assert.Null((await Command<SaveTransferReversalDraftCommand, StockDocumentDto>(services, new(second, original, 2))).Error);
        Assert.Null((await Command<PostTransferReversalCommand, StockDocumentDto>(services, new(second))).Error);
        rows = (await Query<GetStockMovementsQuery, Common.PagedResult<MovementDto>>(services, new(Product))).Value!.Items;
        Assert.Equal(StockReversalStatus.Full, Assert.Single(rows, item => item.Id == original).ReversalStatus);
    }

    [Fact]
    public async Task KardexRejectsNonTransferMovementsAndReadsInactiveWarehouseHistory()
    {
        using var services = Build();
        var (display, main) = await Setup(services);
        await Post(services, StockOperation.Opening, new StockLineInputDto(Product, 10, main, UnitCostTomans: 100));
        await Post(services, StockOperation.Purchase, new StockLineInputDto(Product, 2, main, UnitCostTomans: 100));
        await Post(services, StockOperation.Sale, new StockLineInputDto(Product, 2, main));
        await Post(services, StockOperation.Loss, new StockLineInputDto(Product, 1, main, LossReason: StockLossReason.Breakage));
        var count = Guid.NewGuid();
        Assert.Null((await Command<StartCountCommand, CountDocumentDto>(services, new(count, main))).Error);
        Assert.Null((await Command<SaveCountLineCommand, CountDocumentDto>(services, new(count, new(Product, 10, SurplusUnitCostTomans: 100)))).Error);
        Assert.Null((await Command<PostCountCommand, CountDocumentDto>(services, new(count))).Error);
        var rows = (await Query<GetStockMovementsQuery, Common.PagedResult<MovementDto>>(services, new(Product, main))).Value!.Items;
        Assert.Equal(5, rows.Count);
        foreach (var row in rows)
            Assert.Equal("INV.TRANSFER_REVERSAL_REQUIRED", (await Command<SaveTransferReversalDraftCommand, StockDocumentDto>(services,
                new(Guid.NewGuid(), row.Id, 1))).Error?.Code);
        var unrelated = Guid.NewGuid();
        await Save(services, unrelated, StockOperation.Reverse, new StockLineInputDto(Product, 1, OriginalMovementId: rows[0].Id));
        Assert.Equal("INV.TRANSFER_REVERSAL_REQUIRED", (await Command<PostTransferReversalCommand, StockDocumentDto>(services, new(unrelated))).Error?.Code);
        await Post(services, StockOperation.Transfer, new StockLineInputDto(Product, 10, main, display));
        var repository = services.GetRequiredService<IInventoryRepository>();
        await repository.WriteAsync(state => (state with { Warehouses = state.Warehouses.SetItem(main, state.Warehouses[main] with { IsActive = false }) }, true), default);
        var history = (await Query<GetStockMovementsQuery, Common.PagedResult<MovementDto>>(services, new(Product, main))).Value!;
        Assert.Equal(6, history.TotalCount);
        Assert.Equal(0, history.Items[0].BalanceAfter);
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
