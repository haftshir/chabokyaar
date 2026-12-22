using Chabokyaar.Application.Modules.Catalog.Ports;
using Chabokyaar.Application.Modules.Inventory.DTOs;

namespace Chabokyaar.Application.Modules.Inventory.Ports;

public interface IInitialStockDraftStore
{
    Task<InitialStockDraftDto?> ReadAsync(Guid batchId, CancellationToken token);
    Task<InitialStockDraftDto> UpdateAsync(Guid batchId, Func<InitialStockDraftDto, InitialStockDraftDto> update, CancellationToken token);
    Task RemoveAsync(Guid batchId, CancellationToken token);
}

public interface ICatalogInventoryTransaction
{
    Task<TResult> ExecuteAsync<TResult>(Func<CatalogState, InventoryState, (CatalogState Catalog, InventoryState Inventory, TResult Result)> operation, CancellationToken token);
}
