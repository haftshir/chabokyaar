using Core.Inventory.Enums;

namespace Core.Inventory.ValueObjects;

public sealed record StockLocation
{
    public StockLocationKind Kind { get; }
    public Guid? WarehouseId { get; }

    internal StockLocation(StockLocationKind kind, Guid? warehouseId = null)
    {
        Kind = kind;
        WarehouseId = warehouseId;
    }
}
