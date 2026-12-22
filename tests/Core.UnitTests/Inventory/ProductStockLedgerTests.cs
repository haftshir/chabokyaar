using Core.Inventory.Entities;
using Core.Inventory.Enums;
using Core.Inventory.Exceptions;
using Core.SharedKernel;

namespace Core.UnitTests.Inventory;

public sealed class ProductStockLedgerTests
{
    private static readonly DateTimeOffset PostedAt = new(2026, 12, 18, 10, 0, 0, TimeSpan.FromMinutes(210));
    private readonly Warehouse _shop = Warehouse.Create("فروشگاه", isDefault: true);
    private readonly Warehouse _storage = Warehouse.Create("انبار");
    private readonly ProductStockLedger _ledger = new(Guid.NewGuid(), StockUnit.Counted);

    [Fact]
    public void OpeningAndTransferTrackBothLocationsWithOneGlobalAverage()
    {
        var opening = _ledger.PostOpening(_shop, 5, 100, PostedAt);
        _ledger.PostPurchase(_storage, 5, 200, PostedAt);
        var transfer = _ledger.Transfer(_storage, _shop, 2, PostedAt);

        Assert.Equal(StockLocationKind.Opening, opening.Source.Kind);
        Assert.Equal(TimeSpan.Zero, opening.PostedAt.Offset);
        Assert.Equal(_storage.Id, transfer.Source.WarehouseId);
        Assert.Equal(_shop.Id, transfer.Destination.WarehouseId);
        Assert.Equal(7, _ledger.GetBalance(_shop.Id).Quantity);
        Assert.Equal(3, _ledger.GetBalance(_storage.Id).Quantity);
        Assert.Equal(150, _ledger.GetBalance(_shop.Id).AverageUnitCostTomans);
        Assert.Equal(150, _ledger.GetBalance(_storage.Id).AverageUnitCostTomans);
    }

    [Fact]
    public void StockInAnotherWarehouseCannotCoverAnOutflow()
    {
        _ledger.PostOpening(_storage, 10, 100, PostedAt);

        var error = Assert.Throws<InventoryDomainException>(() => _ledger.PostSale(_shop, 1, PostedAt));

        Assert.Equal("INVENTORY_INSUFFICIENT_STOCK", error.Code);
        Assert.Single(_ledger.Movements);
        Assert.Equal(10, _ledger.TotalQuantity);
    }

    [Fact]
    public void QuantityPrecisionDependsOnStockUnit()
    {
        var weighed = new ProductStockLedger(Guid.NewGuid(), StockUnit.Weighed);

        Assert.Equal("INVENTORY_QUANTITY_PRECISION", Assert.Throws<InventoryDomainException>(
            () => _ledger.PostOpening(_shop, 1.1m, 100, PostedAt)).Code);
        Assert.Equal("INVENTORY_QUANTITY_PRECISION", Assert.Throws<InventoryDomainException>(
            () => weighed.PostOpening(_shop, 1.0001m, 100, PostedAt)).Code);
        weighed.PostOpening(_shop, 1.001m, 100, PostedAt);
        Assert.Equal(1.001m, weighed.TotalQuantity);
        Assert.Equal("INVENTORY_INVALID_QUANTITY", Assert.Throws<InventoryDomainException>(
            () => weighed.PostOpening(_shop, 0m, Money.FromRials(100), PostedAt)).Code);
        Assert.Equal("INVENTORY_QUANTITY_PRECISION", Assert.Throws<InventoryDomainException>(
            () => weighed.RecordCount(_shop, 0.0004m, PostedAt)).Code);
        Assert.Single(weighed.Movements);
        Assert.Equal(StockMovementKind.CountShortage, weighed.RecordCount(_shop, 0m, PostedAt)!.Kind);
        Assert.Equal(0m, weighed.TotalQuantity);
    }

    [Fact]
    public void RialCostsAndLegacyTomanInputsShareOneLedgerWithoutChangingHistoricalCosts()
    {
        var opening = _ledger.PostOpening(_shop, 3, Money.FromRials(101), PostedAt);
        var purchase = _ledger.PostPurchase(_storage, 3, 20m, PostedAt);
        var sale = _ledger.PostSale(_shop, 1, PostedAt);

        Assert.Equal(Money.FromRials(101), opening.UnitCost);
        Assert.Equal(10.1m, opening.UnitCostTomans);
        Assert.Equal(Money.FromRials(200), purchase.UnitCost);
        Assert.Equal(Money.FromRials(150.5m), sale.UnitCost);
        Assert.Equal(15.05m, _ledger.AverageUnitCostTomans);

        _ledger.Reverse(purchase.Id, 3, PostedAt);
        Assert.Equal(Money.FromRials(101), _ledger.GetBalance(_shop.Id).AverageUnitCost);
        Assert.Equal(Money.FromRials(150.5m), sale.UnitCost);
        _ledger.RecordCount(_shop, 4, PostedAt, Money.FromRials(302));
        Assert.Equal(Money.FromRials(201.5m), _ledger.AverageUnitCost);
        Assert.Equal(20.15m, _ledger.GetBalance(_shop.Id).AverageUnitCostTomans);
    }

    [Fact]
    public void VariantsKeepIndependentOpeningBalancesAndCosts()
    {
        var otherVariant = new ProductStockLedger(Guid.NewGuid(), StockUnit.Counted);
        _ledger.PostOpening(_shop, 2, Money.FromRials(101), PostedAt);
        otherVariant.PostOpening(_shop, 5, Money.FromRials(202), PostedAt);

        Assert.Equal(2m, _ledger.TotalQuantity);
        Assert.Equal(5m, otherVariant.TotalQuantity);
        Assert.Equal(Money.FromRials(101), _ledger.AverageUnitCost);
        Assert.Equal(Money.FromRials(202), otherVariant.AverageUnitCost);
        Assert.Equal("INVENTORY_NEGATIVE_UNIT_COST", Assert.Throws<InventoryDomainException>(
            () => otherVariant.PostOpening(_shop, 1, Money.FromRials(-1), PostedAt)).Code);
        Assert.Single(otherVariant.Movements);
    }

    [Fact]
    public void CustomerReturnKeepsTheCurrentAverageAndLinksToTheHistoricalSale()
    {
        _ledger.PostPurchase(_shop, 3, 100, PostedAt);
        var sale = _ledger.PostSale(_shop, 3, PostedAt);
        _ledger.PostPurchase(_shop, 2, 300, PostedAt);

        var reversal = _ledger.Reverse(sale.Id, 2, PostedAt);

        Assert.Equal(StockMovementKind.CustomerReturn, reversal.Kind);
        Assert.Equal(sale.Id, reversal.ReversesMovementId);
        Assert.Equal(sale.Destination, reversal.Source);
        Assert.Equal(100, sale.UnitCostTomans);
        Assert.Equal(300, _ledger.AverageUnitCostTomans);
        Assert.Equal(4, _ledger.TotalQuantity);
        Assert.Equal(StockReversalStatus.Partial, _ledger.GetReversalStatus(sale.Id));
        Assert.Equal("INVENTORY_EXCESS_REVERSAL", Assert.Throws<InventoryDomainException>(
            () => _ledger.Reverse(sale.Id, 2, PostedAt)).Code);
        _ledger.Reverse(sale.Id, 1, PostedAt);
        Assert.Equal(StockReversalStatus.Full, _ledger.GetReversalStatus(sale.Id));
    }

    [Fact]
    public void SupplierReturnReplaysInterveningPurchasesAndPreservesSaleCost()
    {
        var firstPurchase = _ledger.PostPurchase(_shop, 10, 100, PostedAt);
        var sale = _ledger.PostSale(_shop, 4, PostedAt);
        _ledger.PostPurchase(_storage, 6, 200, PostedAt);

        var reversal = _ledger.Reverse(firstPurchase.Id, 2, PostedAt);

        Assert.Equal(StockMovementKind.SupplierReturn, reversal.Kind);
        Assert.Equal(firstPurchase.Id, reversal.ReversesMovementId);
        Assert.Equal(100, reversal.UnitCostTomans);
        Assert.Equal(100, sale.UnitCostTomans);
        Assert.Equal(160, _ledger.AverageUnitCostTomans);
        Assert.Equal(4, _ledger.GetBalance(_shop.Id).Quantity);
        Assert.Equal(6, _ledger.GetBalance(_storage.Id).Quantity);

        _ledger.Reverse(firstPurchase.Id, 4, PostedAt);
        Assert.Equal(200, _ledger.AverageUnitCostTomans);
        Assert.Equal(StockReversalStatus.Partial, _ledger.GetReversalStatus(firstPurchase.Id));
        Assert.Equal(6, _ledger.TotalQuantity);
    }

    [Fact]
    public void SupplierReturnRejectsHistoricalWarehouseShortageEvenAfterReplenishment()
    {
        var purchase = _ledger.PostPurchase(_shop, 10, 100, PostedAt);
        _ledger.PostPurchase(_storage, 20, 100, PostedAt);
        var transfer = _ledger.Transfer(_shop, _storage, 8, PostedAt);
        _ledger.PostPurchase(_shop, 10, 200, PostedAt);
        var previousAverage = _ledger.AverageUnitCostTomans;

        var error = Assert.Throws<InventoryDomainException>(() => _ledger.Reverse(purchase.Id, 3, PostedAt));

        Assert.Equal("INVENTORY_INVALID_REVERSAL_HISTORY", error.Code);
        Assert.Contains(transfer.Id.ToString(), error.Message);
        Assert.Equal(4, _ledger.Movements.Count);
        Assert.Equal(12, _ledger.GetBalance(_shop.Id).Quantity);
        Assert.Equal(previousAverage, _ledger.AverageUnitCostTomans);
        Assert.Equal(StockReversalStatus.None, _ledger.GetReversalStatus(purchase.Id));
    }

    [Fact]
    public void FullSupplierReturnClearsTheAverageWhenItRemovesTheOnlyPurchase()
    {
        var purchase = _ledger.PostPurchase(_shop, 2, 200, PostedAt);
        _ledger.Reverse(purchase.Id, 2, PostedAt);

        Assert.Equal(0, _ledger.TotalQuantity);
        Assert.Null(_ledger.AverageUnitCostTomans);

        _ledger.PostPurchase(_shop, 1, 400, PostedAt);
        Assert.Equal(400, _ledger.AverageUnitCostTomans);
    }

    [Fact]
    public void SupplierReturnKeepsHistoricalSaleCostWhenTheReplayedCostWouldDiffer()
    {
        var first = _ledger.PostPurchase(_shop, 10, 100, PostedAt);
        var second = _ledger.PostPurchase(_shop, 10, 300, PostedAt);
        var sale = _ledger.PostSale(_shop, 5, PostedAt);

        _ledger.Reverse(first.Id, 5, PostedAt);
        Assert.True(_ledger.AverageUnitCostTomans > 200);
        Assert.Equal(200, sale.UnitCostTomans);

        _ledger.Reverse(second.Id, 5, PostedAt);

        Assert.Equal(200, _ledger.AverageUnitCostTomans);
        Assert.Equal(200, sale.UnitCostTomans);
        Assert.Equal(5, _ledger.TotalQuantity);
    }

    [Fact]
    public void ReplayUsesHistoricalCountCostIfThePurchaseThatEstablishedItWasFullyReturned()
    {
        var purchase = _ledger.PostPurchase(_shop, 10, 100, PostedAt);
        _ledger.RecordCount(_shop, 12, PostedAt);

        _ledger.Reverse(purchase.Id, 10, PostedAt);

        Assert.Equal(2, _ledger.TotalQuantity);
        Assert.Equal(100, _ledger.AverageUnitCostTomans);
    }

    [Fact]
    public void StockCountRequiresACostWhenUnknownAndSupportsKeepingOrChangingAverage()
    {
        Assert.Equal("INVENTORY_SURPLUS_COST_REQUIRED", Assert.Throws<InventoryDomainException>(
            () => _ledger.RecordCount(_shop, 2, PostedAt)).Code);
        Assert.Empty(_ledger.Movements);

        _ledger.RecordCount(_shop, 2, PostedAt, surplusUnitCostTomans: 200);
        var surplus = _ledger.RecordCount(_shop, 4, PostedAt);
        Assert.Equal(200, surplus!.UnitCostTomans);
        Assert.Equal(200, _ledger.AverageUnitCostTomans);

        _ledger.RecordCount(_shop, 6, PostedAt, surplusUnitCostTomans: 500);
        Assert.Equal(300, _ledger.AverageUnitCostTomans);
        Assert.Equal(StockMovementKind.CountShortage, _ledger.RecordCount(_shop, 1, PostedAt)!.Kind);
        Assert.Equal(300, _ledger.AverageUnitCostTomans);
        Assert.Null(_ledger.RecordCount(_shop, 1, PostedAt));
    }

    [Fact]
    public void LossRequiresAnExplanationForOtherAndCorrectionPreservesOriginal()
    {
        _ledger.PostOpening(_shop, 4, 100, PostedAt);

        Assert.Equal("INVENTORY_LOSS_DESCRIPTION_REQUIRED", Assert.Throws<InventoryDomainException>(
            () => _ledger.PostLoss(_shop, 2, StockLossReason.Other, PostedAt)).Code);

        var loss = _ledger.PostLoss(_shop, 2, StockLossReason.Other, PostedAt, "نشتی بطری");
        var correction = _ledger.Reverse(loss.Id, 2, PostedAt);
        Assert.Equal(loss.Id, correction.ReversesMovementId);
        Assert.Equal(StockMovementKind.Correction, correction.Kind);
        Assert.Equal("نشتی بطری", loss.Description);
        Assert.Same(loss, _ledger.Movements[1]);
        Assert.Equal(4, _ledger.TotalQuantity);
    }

    [Fact]
    public void InvalidCostsAndInactiveWarehouseLeaveTheLedgerUnchanged()
    {
        Assert.Equal("INVENTORY_NEGATIVE_UNIT_COST", Assert.Throws<InventoryDomainException>(
            () => _ledger.PostPurchase(_shop, 1, -1, PostedAt)).Code);
        _shop.Deactivate();
        Assert.Equal("INVENTORY_INACTIVE_WAREHOUSE", Assert.Throws<InventoryDomainException>(
            () => _ledger.PostOpening(_shop, 1, 100, PostedAt)).Code);
        Assert.Empty(_ledger.Movements);
    }
}
