using System.Collections.Immutable;
using Chabokyaar.Application.Common;

namespace Chabokyaar.Application.Modules.Treasury.DTOs;

public enum TreasuryResourceKind { CashBox, BankAccount, PosTerminal, PaymentGateway }

public sealed record CashBoxInputDto(string Title, decimal OpeningBalanceRials = 0m, bool IsDefault = false);
public sealed record BankAccountInputDto(string BankName, string Title, string CardNumber,
    string? AccountNumber = null, string? Iban = null, decimal OpeningBalanceRials = 0m);
public sealed record PosTerminalInputDto(string Title, string TerminalNumber, int BankIndex, bool IsDefault = false);
public sealed record PaymentGatewayInputDto(string Title, string GatewayCode, int BankIndex);

public sealed record FinancialOnboardingInputDto(
    ImmutableArray<CashBoxInputDto> CashBoxes,
    ImmutableArray<BankAccountInputDto> BankAccounts,
    ImmutableArray<PosTerminalInputDto> PosTerminals,
    ImmutableArray<PaymentGatewayInputDto> PaymentGateways,
    DateOnly OpeningDate);

public sealed record CashBoxDto(Guid Id, string Title, decimal BalanceRials, Guid LedgerAccountId, bool IsDefault);
public sealed record BankAccountDto(Guid Id, string BankName, string Title, string CardNumber,
    string? AccountNumber, string? Iban, decimal BalanceRials, Guid LedgerAccountId);
public sealed record PosTerminalDto(Guid Id, string Title, string TerminalNumber, Guid BankAccountId,
    Guid SourceId, bool IsDefault);
public sealed record PaymentGatewayDto(Guid Id, string Title, string GatewayCode, Guid BankAccountId,
    Guid SourceId);

public sealed record FinancialOnboardingResultDto(
    ImmutableArray<CashBoxDto> CashBoxes,
    ImmutableArray<BankAccountDto> BankAccounts,
    ImmutableArray<PosTerminalDto> PosTerminals,
    ImmutableArray<PaymentGatewayDto> PaymentGateways,
    ImmutableArray<Guid> OpeningJournalIds);

public sealed record FinancialOnboardingReadinessDto(
    int CashBoxCount,
    int BankAccountCount,
    int PosTerminalCount,
    int PaymentGatewayCount,
    int BanksMissingLedgerLinks,
    int CashBoxesMissingLedgerLinks,
    bool CanComplete);
public sealed record OpeningBalanceResultDto(Guid ResourceId, Guid JournalId, decimal AmountRials);

public sealed record FinancialOnboardingResult<T>(T? Value, ImmutableArray<AppError> Errors)
{
    public AppError? Error => Errors.IsDefaultOrEmpty ? null : Errors[0];
    public bool Succeeded => Errors.IsDefaultOrEmpty;
    public static FinancialOnboardingResult<T> Success(T value) => new(value, []);
    public static FinancialOnboardingResult<T> Failure(IEnumerable<AppError> errors) => new(default, [.. errors]);
}
