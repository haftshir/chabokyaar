using Chabokyaar.Application.Modules.Treasury.Ports;
using Core.Accounting.Entities;
using Core.Accounting.Services;

namespace Chabokyaar.Application.Modules.Treasury.Fakes;

public sealed class InMemoryFinancialOnboardingRepository : IFinancialOnboardingRepository
{
    private readonly object _gate = new();
    private FinancialOnboardingState _state = new()
    {
        AccountingDefaults = AccountingDefaults.Create(),
        FiscalYear = FiscalYear.Create($"سال مالی {DateTime.UtcNow.Year}", new DateOnly(DateTime.UtcNow.Year, 1, 1))
    };

    public Task<FinancialOnboardingState> ReadAsync(CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(_state);
        }
    }

    public Task<TResult> WriteAsync<TResult>(Func<FinancialOnboardingState, (FinancialOnboardingState State, TResult Result)> transaction,
        CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var (next, result) = transaction(_state);
            cancellationToken.ThrowIfCancellationRequested();
            _state = next;
            return Task.FromResult(result);
        }
    }
}
