using Core.Inventory.Enums;

namespace Chabokyaar.Application.Modules.Inventory.Queries;

public sealed record GetWarehousesQuery(bool ActiveOnly = false);
public sealed record GetWarehouseDefaultsQuery();
public sealed record GetStockDocumentsQuery(Guid? DocumentId = null, int PageNumber = 1, int PageSize = 25);
public sealed record GetCountDocumentsQuery(Guid? DocumentId = null, int PageNumber = 1, int PageSize = 25);
public sealed record ReviewCountQuery(Guid DocumentId, int PageNumber = 1, int PageSize = 25, string? SearchTerm = null);
public sealed record GetCountSummaryQuery(Guid DocumentId);
public sealed record GetInventoryBalancesQuery(Guid? WarehouseId = null, Guid? ProductId = null,
    int PageNumber = 1, int PageSize = 25);
public sealed record GetStockMovementsQuery(Guid ProductId, Guid? WarehouseId = null, int PageNumber = 1, int PageSize = 25,
    DateTimeOffset? From = null, DateTimeOffset? To = null, StockMovementKind? Kind = null);
public sealed record GetReplacementReportQuery(Guid? WarehouseId = null);
