using Chabokyaar.Application.Modules.Catalog.DTOs;
using Core.Catalog.ValueObjects;
using Core.Inventory.Enums;

namespace Chabokyaar.Application.Modules.Inventory.DTOs;

public enum InventoryAlertKind { LowStock, OutOfStock }
public enum ThresholdSource { None, Unit, Category, Custom }
public sealed record StockThresholdSettingsDto(decimal? CustomQuantity, bool IsEnabled);
public sealed record StockThresholdDto(Guid ProductId, StockUnit Unit, decimal? CustomQuantity, decimal? DefaultQuantity,
    decimal? EffectiveQuantity, ThresholdSource Source, bool IsEnabled, bool IsProductActive, decimal TotalQuantity, bool IsLowStock);
public sealed record InventoryAlertSummaryDto(int LowStockCount, int OutOfStockCount);
public sealed record InventoryAlertProductDto(CatalogItemDto Item, string Group, string CategoryPath, CatalogItemKind Kind,
    decimal? VolumeMl, PerfumeEdition? Edition, string? Quality, string? Scent, string? PackageType, string? FixativeType,
    string? Model, decimal TotalQuantity, decimal? EffectiveThreshold, InventoryAlertKind AlertKind);
public sealed record TransferQuantityDto(Guid ProductId, decimal Quantity);
public sealed record StockThresholdInputDto(Guid ProductId, decimal? CustomQuantity, bool IsEnabled);
public sealed record CategoryStockThresholdDefaultDto(Guid CategoryId, StockUnit Unit, decimal Quantity);
