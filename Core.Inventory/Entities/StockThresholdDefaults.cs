using Core.Inventory.Enums;
using Core.Inventory.Exceptions;

namespace Core.Inventory.Entities;

public sealed class StockThresholdDefaults
{
    private readonly Dictionary<StockUnit, decimal> _unitDefaults = new() { [StockUnit.Counted] = 2m };
    private readonly Dictionary<(Guid CategoryId, StockUnit Unit), decimal> _categoryDefaults = [];

    public void SetUnitDefault(StockUnit unit, decimal quantity)
    {
        StockThreshold.ValidateQuantity(unit, quantity);
        _unitDefaults[unit] = quantity;
    }

    public void SetCategoryDefault(Guid categoryId, StockUnit unit, decimal quantity)
    {
        if (categoryId == Guid.Empty)
            throw new InventoryDomainException("شناسهٔ دسته را وارد کنید.", "INVENTORY_THRESHOLD_CATEGORY_REQUIRED");
        StockThreshold.ValidateQuantity(unit, quantity);
        _categoryDefaults[(categoryId, unit)] = quantity;
    }

    public decimal? Resolve(Guid categoryId, StockUnit unit)
    {
        StockThreshold.ValidateQuantity(unit, 0);
        if (_categoryDefaults.TryGetValue((categoryId, unit), out var categoryQuantity))
            return categoryQuantity;
        return _unitDefaults.TryGetValue(unit, out var unitQuantity) ? unitQuantity : null;
    }
}
