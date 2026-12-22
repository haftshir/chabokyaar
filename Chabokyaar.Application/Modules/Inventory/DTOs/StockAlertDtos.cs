using Chabokyaar.Application.Modules.Catalog.DTOs;
using Core.Catalog.ValueObjects;
using Core.Inventory.Enums;
using System.Collections.Immutable;

namespace Chabokyaar.Application.Modules.Inventory.DTOs;

public enum InventoryAlertKind { LowStock, OutOfStock }
public enum ThresholdSource { None, Unit, Category, Custom }
public sealed record StockThresholdSettingsDto(decimal? CustomQuantity, bool IsEnabled);
public sealed record StockThresholdDto(Guid ProductId, StockUnit Unit, decimal? CustomQuantity, decimal? DefaultQuantity,
    decimal? EffectiveQuantity, ThresholdSource Source, bool IsEnabled, bool IsProductActive, decimal TotalQuantity, bool IsLowStock);
public sealed record InventoryAlertSummaryDto(int LowStockCount, int OutOfStockCount)
{
    public int NeedsAttentionCount => LowStockCount + OutOfStockCount;
}
public sealed record InventoryAlertWarehouseBalanceDto(Guid WarehouseId, string WarehouseName, decimal Quantity);
public sealed record InventoryAlertProductDto(CatalogItemDto Item, string Group, string CategoryPath, CatalogItemKind Kind,
    decimal? VolumeMl, PerfumeEdition? Edition, string? Quality, string? Scent, string? PackageType, string? FixativeType,
    string? Model, decimal TotalQuantity, decimal? EffectiveThreshold, InventoryAlertKind AlertKind,
    ImmutableArray<InventoryAlertWarehouseBalanceDto> WarehouseBalances);
public sealed record TransferQuantityDto(Guid ProductId, decimal Quantity);
public sealed record StockThresholdInputDto(Guid ProductId, decimal? CustomQuantity, bool IsEnabled);
public sealed record CategoryStockThresholdDefaultDto(Guid CategoryId, StockUnit Unit, decimal Quantity);
