using System.Collections.Immutable;
using Chabokyaar.Application.Common;
using Core.Inventory.Enums;

namespace Chabokyaar.Application.Modules.Inventory.DTOs;

public enum StockOperation { Opening, Purchase, Sale, Transfer, Loss, Reverse }

public sealed record InventoryResult<T>(T? Value, AppError? Error = null, int? Line = null);
public sealed record WarehouseInputDto(string Name, string? Description = null, string? Code = null);
public sealed record WarehouseDto(Guid Id, string Code, string Name, string? Description, bool IsDefault, bool IsActive = true);
public sealed record WarehouseDefaultsDto(Guid? GeneralId, Guid? PurchaseId);
public sealed record StockLineInputDto(Guid ProductId, decimal Quantity, Guid? WarehouseId = null,
    Guid? DestinationId = null, decimal? UnitCostTomans = null, StockLossReason? LossReason = null,
    string? Description = null, Guid? OriginalMovementId = null);
public sealed record StockDocumentDto(Guid Id, StockOperation Operation, ImmutableArray<StockLineInputDto> Lines,
    ImmutableArray<Guid> MovementIds, DateTimeOffset? PostedAt, bool IsTransferReversal = false);
public sealed record CountLineInputDto(Guid ProductId, decimal Quantity, string? ShortageReason = null,
    decimal? SurplusUnitCostTomans = null, long? CountedThrough = null);
public sealed record CountLineDto(CountLineInputDto Input, long CountedThrough, Guid? MovementId = null);
public sealed record CountDocumentDto(Guid Id, Guid WarehouseId, ImmutableArray<CountLineDto> Lines, DateTimeOffset? PostedAt);
public sealed record CountReviewRowDto(Guid ProductId, string Name, StockUnit Unit, decimal Recorded,
    decimal? Counted, decimal? Effective, decimal? Difference, bool RequiresReason, bool RequiresCost,
    bool RequiresReview, long CurrentCursor);
public sealed record CountSummaryDto(int Total, int Counted, int Uncounted, int Shortage, int Surplus, int Equal);
public sealed record InventoryBalanceDto(Guid ProductId, string Name, StockUnit Unit, decimal Quantity,
    decimal? AverageUnitCostTomans, Guid? WarehouseId);
public sealed record MovementDto(Guid Id, Guid ProductId, StockMovementKind Kind, Guid? WarehouseSourceId,
    Guid? WarehouseDestinationId, decimal Quantity, decimal? UnitCostTomans, DateTimeOffset PostedAt,
    Guid? ReversesMovementId, StockReversalStatus ReversalStatus, StockLossReason? LossReason, string? Description,
    decimal BalanceAfter = 0, decimal RemainingTransferReversalQuantity = 0);
public sealed record ReplacementReportDto(int ProductTypes, IReadOnlyDictionary<StockUnit, decimal> AmountsByUnit,
    decimal PricedValueTomans, IReadOnlyList<Guid> UnpricedProducts);
