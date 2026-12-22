using Core.Inventory.Entities;
using Core.Inventory.Enums;
using Core.Inventory.Exceptions;

namespace Core.UnitTests.Inventory;

public sealed class StockThresholdTests
{
    private readonly Guid _categoryId = Guid.NewGuid();
    private readonly StockThresholdDefaults _defaults = new();

    [Fact]
    public void AlertsAtBoundaryAcrossWarehousesAndTransferDoesNotChangeAlert()
    {
        var ledger = new ProductStockLedger(Guid.NewGuid(), StockUnit.Counted);
        var threshold = new StockThreshold(ledger.ProductId, ledger.Unit);
        var shop = Warehouse.Create("مغازه");
        var storage = Warehouse.Create("انبار");
        var date = DateTimeOffset.UtcNow;
        _defaults.SetCategoryDefault(_categoryId, ledger.Unit, 10);
        ledger.PostOpening(shop, 3, 100, date);
        ledger.PostOpening(storage, 20, 100, date);
        Assert.False(threshold.IsLowStock(ledger, _defaults, _categoryId, true));
        ledger.Transfer(storage, shop, 4, date);
        Assert.False(threshold.IsLowStock(ledger, _defaults, _categoryId, true));
        ledger.PostLoss(storage, 13, StockLossReason.Waste, date);
        Assert.True(threshold.IsLowStock(ledger, _defaults, _categoryId, true));
    }

    [Fact]
    public void CustomValueOverridesLiveCategoryAndUnitDefaultsUntilReset()
    {
        var threshold = new StockThreshold(Guid.NewGuid(), StockUnit.Counted);
        Assert.Equal(2m, threshold.ResolveQuantity(_defaults, _categoryId));
        _defaults.SetCategoryDefault(_categoryId, StockUnit.Counted, 10);
        Assert.Equal(10m, threshold.ResolveQuantity(_defaults, _categoryId));
        threshold.SetCustomQuantity(5);
        _defaults.SetCategoryDefault(_categoryId, StockUnit.Counted, 12);
        Assert.Equal(5m, threshold.ResolveQuantity(_defaults, _categoryId));
        threshold.UseDefault();
        Assert.Equal(12m, threshold.ResolveQuantity(_defaults, _categoryId));
    }

    [Fact]
    public void ZeroIsAValidThresholdAndDisabledOrArchivedProductsKeepTheirSettings()
    {
        var ledger = new ProductStockLedger(Guid.NewGuid(), StockUnit.Counted);
        var threshold = new StockThreshold(ledger.ProductId, ledger.Unit);
        threshold.SetCustomQuantity(0);
        Assert.True(threshold.IsLowStock(ledger, _defaults, _categoryId, true));
        Assert.False(threshold.IsLowStock(ledger, _defaults, _categoryId, false));
        threshold.Disable();
        Assert.False(threshold.IsLowStock(ledger, _defaults, _categoryId, true));
        threshold.Enable();
        Assert.Equal(0m, threshold.CustomQuantity);
        Assert.True(threshold.IsLowStock(ledger, _defaults, _categoryId, true));
        ledger.PostOpening(Warehouse.Create("انبار"), 1, 100, DateTimeOffset.UtcNow);
        Assert.False(threshold.IsLowStock(ledger, _defaults, _categoryId, true));
    }

    [Fact]
    public void LiquidDefaultsAndCustomValuesRespectUnitPrecision()
    {
        var threshold = new StockThreshold(Guid.NewGuid(), StockUnit.Weighed);
        var fixative = Guid.NewGuid();
        Assert.Null(threshold.ResolveQuantity(_defaults, _categoryId));
        _defaults.SetCategoryDefault(_categoryId, StockUnit.Weighed, 250m);
        _defaults.SetCategoryDefault(fixative, StockUnit.Weighed, 2000m);
        Assert.Equal(250m, threshold.ResolveQuantity(_defaults, _categoryId));
        Assert.Equal(2000m, threshold.ResolveQuantity(_defaults, fixative));
        threshold.SetCustomQuantity(1.125m);
        Assert.Throws<InventoryDomainException>(() => threshold.SetCustomQuantity(1.0001m));
        Assert.Throws<InventoryDomainException>(() => threshold.SetCustomQuantity(-1));
        Assert.Throws<InventoryDomainException>(() => _defaults.SetUnitDefault(StockUnit.Counted, 1.5m));
        Assert.Equal(1.125m, threshold.CustomQuantity);
        Assert.Throws<InventoryDomainException>(() => threshold.IsLowStock(new ProductStockLedger(Guid.NewGuid(), StockUnit.Weighed), _defaults, _categoryId, true));
    }
}
