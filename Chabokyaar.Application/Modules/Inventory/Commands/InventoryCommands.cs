using System.Collections.Immutable;
using Chabokyaar.Application.Modules.Inventory.DTOs;

namespace Chabokyaar.Application.Modules.Inventory.Commands;

public sealed record SetupWarehousesCommand(Guid OperationId, ImmutableArray<WarehouseInputDto> Warehouses,
    int GeneralIndex = 0, int PurchaseIndex = 0, bool Skip = false);
public sealed record SaveWarehouseCommand(WarehouseInputDto Warehouse, Guid? Id = null, bool? IsActive = null);
public sealed record SetWarehouseDefaultsCommand(Guid GeneralId, Guid PurchaseId);
public sealed record SaveStockDraftCommand(Guid DocumentId, StockOperation Operation, ImmutableArray<StockLineInputDto> Lines);
public sealed record PostStockDocumentCommand(Guid DocumentId);
public sealed record SaveTransferReversalDraftCommand(Guid DocumentId, Guid OriginalMovementId, decimal Quantity);
public sealed record PostTransferReversalCommand(Guid DocumentId);
public sealed record StartCountCommand(Guid DocumentId, Guid WarehouseId);
public sealed record SaveCountLineCommand(Guid DocumentId, CountLineInputDto Line, bool Recount = false);
public sealed record PostCountCommand(Guid DocumentId);
public sealed record FillUncountedPageCommand(Guid DocumentId, ImmutableArray<Guid> ProductIds);
