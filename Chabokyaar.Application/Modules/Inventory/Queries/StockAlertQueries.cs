using Chabokyaar.Application.Modules.Inventory.DTOs;

namespace Chabokyaar.Application.Modules.Inventory.Queries;

public sealed record GetStockThresholdQuery(Guid ProductId);
public sealed record GetInventoryAlertSummaryQuery();
public sealed record GetInventoryAlertProductsQuery(InventoryAlertKind? Kind = null, int PageNumber = 1, int PageSize = 20,
    string? SearchTerm = null, Guid? CategoryId = null, string? Brand = null, Guid? WarehouseId = null);
