namespace Chabokyaar.Application.Modules.Inventory.DTOs;

public sealed record ReplacementWarehouseDto(
    Guid WarehouseId,
    string WarehouseName,
    decimal CountedQuantity,
    decimal EssenceMilliliters,
    decimal ReplacementValueTomans,
    decimal EstimatedSaleValueTomans,
    int UnpricedProductCount);

public sealed record ReplacementDashboardDto(
    int ProductTypes,
    decimal CountedQuantity,
    decimal LiquidMilliliters,
    decimal ReplacementValueTomans,
    int UnpricedProductCount,
    IReadOnlyList<ReplacementWarehouseDto> Warehouses);
