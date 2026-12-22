using Core.Inventory.Enums;
using Core.SharedKernel;

namespace Core.Inventory.ValueObjects;

public sealed record StockBalance(
    Guid WarehouseId,
    Guid ProductId,
    StockUnit Unit,
    decimal Quantity,
    Money? AverageUnitCost)
{
    public decimal? AverageUnitCostTomans => AverageUnitCost?.Rials / 10m;
}
