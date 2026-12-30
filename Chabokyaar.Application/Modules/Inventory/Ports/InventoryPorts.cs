using System.Collections.Immutable;
using Chabokyaar.Application.Modules.Inventory.DTOs;
using Core.Inventory.Enums;
using Chabokyaar.Application.Modules.Catalog.Ports;

namespace Chabokyaar.Application.Modules.Inventory.Ports;

public sealed record InventoryItemDto(Guid Id, string Name, StockUnit Unit, decimal? ReplacementPriceTomans,
    bool IsActive = true, bool IsFragranceEssence = false);
public sealed record InventoryItemsResult(bool Available, ImmutableArray<InventoryItemDto> Items);

public interface IInventoryCatalogReader
{
    Task<InventoryItemsResult> ReadAsync(CancellationToken cancellationToken);
}

public sealed record InventoryPosting(Guid Id, StockUnit Unit, StockOperation Operation, StockLineInputDto Line,
    DateTimeOffset PostedAt, bool IsCount = false);

public sealed record InventoryState(
    ImmutableDictionary<Guid, WarehouseDto> Warehouses,
    WarehouseDefaultsDto Defaults,
    ImmutableDictionary<Guid, StockDocumentDto> Documents,
    ImmutableDictionary<Guid, CountDocumentDto> Counts,
    ImmutableList<InventoryPosting> Postings,
    ImmutableDictionary<Guid, WarehouseDefaultsDto> SetupOperations)
{
    public CatalogState Catalog { get; init; } = CatalogState.Empty;
    public ImmutableDictionary<Guid, StockThresholdSettingsDto> Thresholds { get; init; } = ImmutableDictionary<Guid, StockThresholdSettingsDto>.Empty;
    public ImmutableDictionary<(Guid CategoryId, StockUnit Unit), decimal> ThresholdCategoryDefaults { get; init; } = ImmutableDictionary<(Guid, StockUnit), decimal>.Empty;
    public ImmutableDictionary<Guid, InitialStockBatchResult> InitialStockBatches { get; init; } = ImmutableDictionary<Guid, InitialStockBatchResult>.Empty;
    public static InventoryState Empty { get; } = new(
        ImmutableDictionary<Guid, WarehouseDto>.Empty, new(null, null),
        ImmutableDictionary<Guid, StockDocumentDto>.Empty, ImmutableDictionary<Guid, CountDocumentDto>.Empty,
        ImmutableList<InventoryPosting>.Empty, ImmutableDictionary<Guid, WarehouseDefaultsDto>.Empty);
}

public interface IInventoryRepository
{
    Task<InventoryState> ReadAsync(CancellationToken cancellationToken);
    Task<TResult> WriteAsync<TResult>(Func<InventoryState, (InventoryState State, TResult Result)> transaction,
        CancellationToken cancellationToken);
}
