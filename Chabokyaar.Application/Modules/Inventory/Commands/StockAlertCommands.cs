using System.Collections.Immutable;
using Chabokyaar.Application.Modules.Inventory.DTOs;
using Core.Inventory.Enums;

namespace Chabokyaar.Application.Modules.Inventory.Commands;

public sealed record SaveGroupTransferDraftCommand(Guid DocumentId, Guid SourceId, Guid DestinationId, ImmutableArray<TransferQuantityDto> Lines);
public sealed record SetStockThresholdCommand(Guid ProductId, decimal? CustomQuantity, bool IsEnabled);
public sealed record SetGroupStockThresholdCommand(ImmutableArray<StockThresholdInputDto> Lines);
public sealed record SetCategoryStockThresholdDefaultCommand(Guid CategoryId, StockUnit Unit, decimal Quantity);
