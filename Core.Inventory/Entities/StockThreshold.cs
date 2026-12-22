using Core.Inventory.Enums;
using Core.Inventory.Exceptions;

namespace Core.Inventory.Entities;

public sealed class StockThreshold
{
    public Guid ProductId { get; }
    public StockUnit Unit { get; }
    public decimal? CustomQuantity { get; private set; }
    public bool IsEnabled { get; private set; } = true;

    public StockThreshold(Guid productId, StockUnit unit)
    {
        if (productId == Guid.Empty)
            throw new InventoryDomainException("شناسهٔ کالا را وارد کنید.", "INVENTORY_PRODUCT_REQUIRED");
        ValidateQuantity(unit, 0);
        ProductId = productId;
        Unit = unit;
    }

    public void SetCustomQuantity(decimal quantity)
    {
        ValidateQuantity(Unit, quantity);
        CustomQuantity = quantity;
    }

    public void UseDefault() => CustomQuantity = null;
    public void Disable() => IsEnabled = false;
    public void Enable() => IsEnabled = true;

    public decimal? ResolveQuantity(StockThresholdDefaults defaults, Guid categoryId) =>
        CustomQuantity ?? defaults.Resolve(categoryId, Unit);

    public bool IsLowStock(ProductStockLedger ledger, StockThresholdDefaults defaults, Guid categoryId, bool isProductActive)
    {
        if (ledger.ProductId != ProductId || ledger.Unit != Unit)
            throw new InventoryDomainException("کاردکس با قلم و واحد آستانه مطابقت ندارد.", "INVENTORY_THRESHOLD_LEDGER_MISMATCH");

        return IsEnabled && isProductActive && ResolveQuantity(defaults, categoryId) is { } quantity
            && ledger.TotalQuantity <= quantity;
    }

    internal static void ValidateQuantity(StockUnit unit, decimal quantity)
    {
        if (!Enum.IsDefined(unit))
            throw new InventoryDomainException("نوع واحد کالا معتبر نیست.", "INVENTORY_INVALID_UNIT");
        if (quantity < 0)
            throw new InventoryDomainException("آستانه نمی‌تواند منفی باشد.", "INVENTORY_INVALID_THRESHOLD");
        if (decimal.Round(quantity, unit == StockUnit.Counted ? 0 : 3) != quantity)
            throw new InventoryDomainException("دقت مقدار آستانه با واحد کالا مطابقت ندارد.", "INVENTORY_QUANTITY_PRECISION");
    }
}
