namespace Chabokyaar.Application.Modules.Platform.Services;

public sealed class PlatformWorkflowGate : IDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);

    internal async Task<TResult> RunAsync<TResult>(Func<Task<TResult>> action, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            return await action();
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Dispose() => _gate.Dispose();
}
