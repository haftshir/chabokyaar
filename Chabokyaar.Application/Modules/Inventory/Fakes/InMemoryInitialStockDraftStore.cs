using Chabokyaar.Application.Modules.Inventory.DTOs;
using Chabokyaar.Application.Modules.Inventory.Ports;

namespace Chabokyaar.Application.Modules.Inventory.Fakes;

public sealed class InMemoryInitialStockDraftStore : IInitialStockDraftStore
{
    private readonly object _gate = new();
    private readonly Dictionary<Guid, InitialStockDraftDto> _drafts = [];

    public Task<InitialStockDraftDto?> ReadAsync(Guid batchId, CancellationToken token)
    {
        lock (_gate) { token.ThrowIfCancellationRequested(); return Task.FromResult(_drafts.GetValueOrDefault(batchId)); }
    }
    public Task<InitialStockDraftDto> UpdateAsync(Guid batchId, Func<InitialStockDraftDto, InitialStockDraftDto> update, CancellationToken token)
    {
        lock (_gate)
        {
            token.ThrowIfCancellationRequested();
            var result = update(_drafts.GetValueOrDefault(batchId) ?? new(batchId, []));
            _drafts[batchId] = result;
            return Task.FromResult(result);
        }
    }
    public Task RemoveAsync(Guid batchId, CancellationToken token)
    {
        lock (_gate) { token.ThrowIfCancellationRequested(); _drafts.Remove(batchId); return Task.CompletedTask; }
    }
}
