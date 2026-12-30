using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.Inventory.DTOs;
using Chabokyaar.Application.Modules.Inventory.Services;

namespace Chabokyaar.Application.Modules.Inventory.Queries;

public sealed record GetReplacementDashboardQuery;

public sealed class GetReplacementDashboardQueryHandler(InventoryReadService reads)
    : IQueryHandler<GetReplacementDashboardQuery, InventoryResult<ReplacementDashboardDto>>
{
    public Task<InventoryResult<ReplacementDashboardDto>> HandleAsync(
        GetReplacementDashboardQuery query, CancellationToken cancellationToken = default) =>
        reads.ReplacementDashboardAsync(cancellationToken);
}
