using System.Collections.Immutable;
using Chabokyaar.Application.Modules.Inventory.DTOs;

namespace Chabokyaar.Application.Modules.Inventory.Queries;

public sealed record GetInitialStockDraftQuery(Guid BatchId);
public sealed record CheckInitialStockCardQuery(InitialStockCardDto Card);
public sealed record GetStoreInventoryProductsQuery(string? SearchTerm = null, Guid? CategoryId = null, string? Brand = null,
    ImmutableArray<Guid> WarehouseIds = default, int PageNumber = 1, int PageSize = 20);
