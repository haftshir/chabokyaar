using Core.Inventory.Enums;

namespace Core.Inventory.ValueObjects;

public sealed record StockBalance(
    Guid WarehouseId,
    Guid ProductId,
    StockUnit Unit,
    decimal Quantity,
    decimal? AverageUnitCostTomans);
