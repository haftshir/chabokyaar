using Chabokyaar.Application.Modules.Treasury.DTOs;
using Core.Accounting.Entities;
using Core.Accounting.Services;
using Core.Treasury.Entities;

namespace Chabokyaar.Application.Modules.Treasury.Ports;

public sealed class FinancialOnboardingState
{
    public required AccountingDefaults AccountingDefaults { get; init; }
    public required FiscalYear FiscalYear { get; init; }
    public Dictionary<Guid, CashBox> CashBoxes { get; init; } = [];
    public Dictionary<Guid, BankAccount> BankAccounts { get; init; } = [];
    public Dictionary<Guid, PosTerminal> PosTerminals { get; init; } = [];
    public Dictionary<Guid, PaymentGateway> PaymentGateways { get; init; } = [];
    public List<JournalEntry> OpeningJournals { get; init; } = [];
    public Dictionary<Guid, FinancialOnboardingResultDto> CompletedOperations { get; init; } = [];
}

public interface IFinancialOnboardingRepository
{
    Task<FinancialOnboardingState> ReadAsync(CancellationToken cancellationToken);
    Task<TResult> WriteAsync<TResult>(Func<FinancialOnboardingState, (FinancialOnboardingState State, TResult Result)> transaction,
        CancellationToken cancellationToken);
}
