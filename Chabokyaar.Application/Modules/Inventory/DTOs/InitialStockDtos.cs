using System.Collections.Immutable;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Catalog.DTOs;

namespace Chabokyaar.Application.Modules.Inventory.DTOs;

public sealed record OpeningAllocationDto(Guid WarehouseId, decimal Quantity);
public sealed record InitialStockVariantDto(CatalogVariantInputDto Item, decimal? PurchasePriceRials,
    decimal? ReplacementPriceRials, ImmutableArray<OpeningAllocationDto> Allocations);
public sealed record InitialStockCardDto(Guid Id, CatalogProfileInputDto Profile, ImmutableArray<InitialStockVariantDto> Variants);
public sealed record InitialStockDraftDto(Guid BatchId, ImmutableArray<InitialStockCardDto> Cards, int SchemaVersion = 1);
public sealed record InitialStockItemResult(Guid CardId, Guid VariantId, Guid ItemId, bool AlreadyExists,
    ImmutableArray<Guid> MovementIds);
public sealed record InitialStockBatchResult(Guid BatchId, ImmutableArray<InitialStockItemResult> Items,
    AppError? Error = null, Guid? CardId = null, Guid? VariantId = null, Guid? WarehouseId = null);
public sealed record StoreInventoryProductDto(CatalogItemDto Item, decimal Quantity, decimal? AverageUnitCostRials);
public sealed record InitialStockDuplicateDto(Guid VariantId, Guid ExistingItemId, bool IsActive);
