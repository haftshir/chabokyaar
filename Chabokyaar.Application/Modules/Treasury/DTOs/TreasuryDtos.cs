using System.Collections.Immutable;

namespace Chabokyaar.Application.Modules.Treasury.DTOs;

public enum TreasuryEntryKind
{
    Receipt = 1,
    Payment = 2,
    Transfer = 3,
    Reversal = 4
}

public sealed record TreasuryResourceDto(
    Guid Id,
    TreasuryResourceKind Kind,
    string Title,
    string? BankName,
    string? CardNumber,
    string? AccountNumber,
    string? Iban,
    decimal BalanceRials,
    Guid LedgerAccountId,
    bool IsActive,
    bool IsDefault,
    Guid? BankAccountId);

public sealed record TreasuryDashboardDto(
    decimal TotalBalanceRials,
    ImmutableArray<TreasuryResourceDto> Resources,
    ImmutableArray<TreasuryLedgerRowDto> RecentEntries);

public sealed record TreasuryLedgerRowDto(
    Guid Id,
    TreasuryEntryKind Kind,
    Guid? SourceResourceId,
    Guid? TargetResourceId,
    Guid PartyId,
    decimal AmountRials,
    DateTimeOffset OccurredOnUtc,
    decimal? BalanceAfterSourceRials,
    decimal? BalanceAfterTargetRials,
    Guid? JournalEntryId,
    bool IsReversal,
    Guid? OriginalEntryId,
    string Description,
    string? SourceResourceTitle = null,
    string? TargetResourceTitle = null,
    string? PartyName = null);

public sealed record TreasuryEntryDetailsDto(
    TreasuryLedgerRowDto Entry,
    TreasuryResourceDto? Source,
    TreasuryResourceDto? Target);

public sealed record TreasuryTransferRowDto(
    Guid Id,
    Guid SourceResourceId,
    Guid TargetResourceId,
    decimal AmountRials,
    Guid PartyId,
    DateTimeOffset OccurredOnUtc,
    Guid? JournalEntryId,
    string SourceResourceTitle = "",
    string TargetResourceTitle = "",
    string PartyName = "");

public sealed record TreasuryReceiptPaymentRowDto(
    Guid Id,
    TreasuryEntryKind Kind,
    Guid ResourceId,
    Guid PartyId,
    decimal AmountRials,
    Guid? ReferenceDocumentId,
    DateTimeOffset OccurredOnUtc,
    Guid? JournalEntryId,
    string ResourceTitle = "",
    string PartyName = "");

public sealed record TreasuryPartyDto(Guid Id, string Name);

public sealed record TreasuryPosTerminalInputDto(string Title, string TerminalNumber, Guid BankAccountId, bool IsDefault = false);

public sealed record TreasuryPaymentGatewayInputDto(string Title, string GatewayCode, Guid BankAccountId);

public sealed record CreateTreasuryTransferInputDto(
    Guid SourceResourceId,
    Guid TargetResourceId,
    decimal AmountRials,
    Guid PartyId,
    string Description = "");

public sealed record CreateTreasuryReceiptInputDto(
    Guid ResourceId,
    Guid PartyId,
    decimal AmountRials,
    Guid? ReferenceDocumentId = null,
    string Description = "");

public sealed record CreateTreasuryPaymentInputDto(
    Guid ResourceId,
    Guid PartyId,
    decimal AmountRials,
    Guid? ReferenceDocumentId = null,
    string Description = "");

public sealed record TreasuryResult<T>(T? Value, ImmutableArray<Common.AppError> Errors)
{
    public bool Succeeded => Errors.IsDefaultOrEmpty;
    public static TreasuryResult<T> Success(T value) => new(value, []);
    public static TreasuryResult<T> Failure(Common.AppError error) => new(default, [error]);
}
