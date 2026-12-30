using Chabokyaar.Application.Modules.AiFragrance.Ports;

namespace Chabokyaar.Application.Modules.AiFragrance.Fakes;

public sealed class InMemoryWorkshopSettingsRepository : IWorkshopSettingsRepository
{
    private readonly object _gate = new();
    private WorkshopSettingsState _state = WorkshopSettingsState.CreateDefault();

    public Task<WorkshopSettingsState> ReadAsync(CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(_state);
        }
    }

    public Task<TResult> WriteAsync<TResult>(
        Func<WorkshopSettingsState, (WorkshopSettingsState NextState, TResult Result)> transaction,
        CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var (nextState, result) = transaction(_state);
            cancellationToken.ThrowIfCancellationRequested();
            _state = nextState;
            return Task.FromResult(result);
        }
    }
}
