using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Inventory.DTOs;
using Chabokyaar.Application.Modules.Inventory.Services;

namespace Chabokyaar.Application.Modules.Inventory.Queries;

public sealed class GetWarehousesQueryHandler(InventoryReadService reads)
    : IQueryHandler<GetWarehousesQuery, InventoryResult<IReadOnlyList<WarehouseDto>>>
{
    public Task<InventoryResult<IReadOnlyList<WarehouseDto>>> HandleAsync(GetWarehousesQuery query, CancellationToken cancellationToken = default) =>
        reads.WarehousesAsync(cancellationToken, query.ActiveOnly);
}

public sealed class GetCountSummaryQueryHandler(InventoryReadService reads)
    : IQueryHandler<GetCountSummaryQuery, InventoryResult<CountSummaryDto>>
{
    public Task<InventoryResult<CountSummaryDto>> HandleAsync(GetCountSummaryQuery query, CancellationToken cancellationToken = default) =>
        reads.CountSummaryAsync(query, cancellationToken);
}

public sealed class GetWarehouseDefaultsQueryHandler(InventoryReadService reads)
    : IQueryHandler<GetWarehouseDefaultsQuery, InventoryResult<WarehouseDefaultsDto>>
{
    public Task<InventoryResult<WarehouseDefaultsDto>> HandleAsync(GetWarehouseDefaultsQuery query, CancellationToken cancellationToken = default) =>
        reads.DefaultsAsync(cancellationToken);
}

public sealed class GetStockDocumentsQueryHandler(InventoryReadService reads)
    : IQueryHandler<GetStockDocumentsQuery, InventoryResult<PagedResult<StockDocumentDto>>>
{
    public Task<InventoryResult<PagedResult<StockDocumentDto>>> HandleAsync(GetStockDocumentsQuery query, CancellationToken cancellationToken = default) =>
        reads.DocumentsAsync(query, cancellationToken);
}

public sealed class GetCountDocumentsQueryHandler(InventoryReadService reads)
    : IQueryHandler<GetCountDocumentsQuery, InventoryResult<PagedResult<CountDocumentDto>>>
{
    public Task<InventoryResult<PagedResult<CountDocumentDto>>> HandleAsync(GetCountDocumentsQuery query, CancellationToken cancellationToken = default) =>
        reads.CountsAsync(query, cancellationToken);
}

public sealed class ReviewCountQueryHandler(InventoryReadService reads)
    : IQueryHandler<ReviewCountQuery, InventoryResult<PagedResult<CountReviewRowDto>>>
{
    public Task<InventoryResult<PagedResult<CountReviewRowDto>>> HandleAsync(ReviewCountQuery query, CancellationToken cancellationToken = default) =>
        reads.ReviewAsync(query, cancellationToken);
}

public sealed class GetInventoryBalancesQueryHandler(InventoryReadService reads)
    : IQueryHandler<GetInventoryBalancesQuery, InventoryResult<PagedResult<InventoryBalanceDto>>>
{
    public Task<InventoryResult<PagedResult<InventoryBalanceDto>>> HandleAsync(GetInventoryBalancesQuery query, CancellationToken cancellationToken = default) =>
        reads.BalancesAsync(query, cancellationToken);
}

public sealed class GetStockMovementsQueryHandler(InventoryReadService reads)
    : IQueryHandler<GetStockMovementsQuery, InventoryResult<PagedResult<MovementDto>>>
{
    public Task<InventoryResult<PagedResult<MovementDto>>> HandleAsync(GetStockMovementsQuery query, CancellationToken cancellationToken = default) =>
        reads.MovementsAsync(query, cancellationToken);
}

public sealed class GetReplacementReportQueryHandler(InventoryReadService reads)
    : IQueryHandler<GetReplacementReportQuery, InventoryResult<ReplacementReportDto>>
{
    public Task<InventoryResult<ReplacementReportDto>> HandleAsync(GetReplacementReportQuery query, CancellationToken cancellationToken = default) =>
        reads.ReplacementAsync(query, cancellationToken);
}
