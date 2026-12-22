using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.Inventory.DTOs;
using Chabokyaar.Application.Modules.Inventory.Services;

namespace Chabokyaar.Application.Modules.Inventory.Commands;

public sealed class SetupWarehousesCommandHandler(WarehouseWorkflows workflows)
    : ICommandHandler<SetupWarehousesCommand, InventoryResult<WarehouseDefaultsDto>>
{
    public Task<InventoryResult<WarehouseDefaultsDto>> HandleAsync(SetupWarehousesCommand command, CancellationToken cancellationToken = default) =>
        workflows.SetupAsync(command, cancellationToken);
}

public sealed class SaveWarehouseCommandHandler(WarehouseWorkflows workflows)
    : ICommandHandler<SaveWarehouseCommand, InventoryResult<WarehouseDto>>
{
    public Task<InventoryResult<WarehouseDto>> HandleAsync(SaveWarehouseCommand command, CancellationToken cancellationToken = default) =>
        workflows.SaveAsync(command, cancellationToken);
}

public sealed class SetWarehouseDefaultsCommandHandler(WarehouseWorkflows workflows)
    : ICommandHandler<SetWarehouseDefaultsCommand, InventoryResult<WarehouseDefaultsDto>>
{
    public Task<InventoryResult<WarehouseDefaultsDto>> HandleAsync(SetWarehouseDefaultsCommand command, CancellationToken cancellationToken = default) =>
        workflows.SetDefaultsAsync(command, cancellationToken);
}

public sealed class SaveStockDraftCommandHandler(StockWorkflows workflows)
    : ICommandHandler<SaveStockDraftCommand, InventoryResult<StockDocumentDto>>
{
    public Task<InventoryResult<StockDocumentDto>> HandleAsync(SaveStockDraftCommand command, CancellationToken cancellationToken = default) =>
        workflows.SaveAsync(command, cancellationToken);
}

public sealed class PostStockDocumentCommandHandler(StockWorkflows workflows)
    : ICommandHandler<PostStockDocumentCommand, InventoryResult<StockDocumentDto>>
{
    public Task<InventoryResult<StockDocumentDto>> HandleAsync(PostStockDocumentCommand command, CancellationToken cancellationToken = default) =>
        workflows.PostAsync(command, cancellationToken);
}

public sealed class SaveTransferReversalDraftCommandHandler(StockWorkflows workflows)
    : ICommandHandler<SaveTransferReversalDraftCommand, InventoryResult<StockDocumentDto>>
{
    public Task<InventoryResult<StockDocumentDto>> HandleAsync(SaveTransferReversalDraftCommand command, CancellationToken cancellationToken = default) =>
        workflows.SaveTransferReversalAsync(command, cancellationToken);
}

public sealed class PostTransferReversalCommandHandler(StockWorkflows workflows)
    : ICommandHandler<PostTransferReversalCommand, InventoryResult<StockDocumentDto>>
{
    public Task<InventoryResult<StockDocumentDto>> HandleAsync(PostTransferReversalCommand command, CancellationToken cancellationToken = default) =>
        workflows.PostTransferReversalAsync(command, cancellationToken);
}

public sealed class StartCountCommandHandler(CountWorkflows workflows)
    : ICommandHandler<StartCountCommand, InventoryResult<CountDocumentDto>>
{
    public Task<InventoryResult<CountDocumentDto>> HandleAsync(StartCountCommand command, CancellationToken cancellationToken = default) =>
        workflows.StartAsync(command, cancellationToken);
}

public sealed class SaveCountLineCommandHandler(CountWorkflows workflows)
    : ICommandHandler<SaveCountLineCommand, InventoryResult<CountDocumentDto>>
{
    public Task<InventoryResult<CountDocumentDto>> HandleAsync(SaveCountLineCommand command, CancellationToken cancellationToken = default) =>
        workflows.SaveAsync(command, cancellationToken);
}

public sealed class PostCountCommandHandler(CountWorkflows workflows)
    : ICommandHandler<PostCountCommand, InventoryResult<CountDocumentDto>>
{
    public Task<InventoryResult<CountDocumentDto>> HandleAsync(PostCountCommand command, CancellationToken cancellationToken = default) =>
        workflows.PostAsync(command, cancellationToken);
}

public sealed class FillUncountedPageCommandHandler(CountWorkflows workflows)
    : ICommandHandler<FillUncountedPageCommand, InventoryResult<CountDocumentDto>>
{
    public Task<InventoryResult<CountDocumentDto>> HandleAsync(FillUncountedPageCommand command, CancellationToken cancellationToken = default) =>
        workflows.FillAsync(command, cancellationToken);
}
