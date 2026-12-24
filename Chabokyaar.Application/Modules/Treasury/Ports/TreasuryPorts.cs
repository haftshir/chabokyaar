using System.Collections.Immutable;
using Chabokyaar.Application.Modules.Treasury.DTOs;

namespace Chabokyaar.Application.Modules.Treasury.Ports;

public sealed record TreasuryResourceSnapshot(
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
    Guid? BankAccountId,
    bool HasOperationalHistory);

public sealed record TreasuryLedgerEntrySnapshot(
    Guid Id,
    TreasuryEntryKind Kind,
    Guid? SourceResourceId,
    Guid? TargetResourceId,
    Guid PartyId,
    decimal AmountRials,
    Guid? ReferenceDocumentId,
    DateTimeOffset OccurredOnUtc,
    decimal? BalanceAfterSourceRials,
    decimal? BalanceAfterTargetRials,
    Guid? JournalEntryId,
    bool IsReversal,
    Guid? OriginalEntryId,
    string Description);

public sealed record TreasuryState(
    long Version,
    ImmutableDictionary<Guid, TreasuryResourceSnapshot> Resources,
    ImmutableArray<TreasuryLedgerEntrySnapshot> LedgerEntries)
{
    public static TreasuryState Empty => new(0, ImmutableDictionary<Guid, TreasuryResourceSnapshot>.Empty, []);
}

public sealed record TreasuryPostingRequest(
    Guid OperationId,
    TreasuryEntryKind Kind,
    decimal AmountRials,
    Guid? SourceResourceId,
    Guid? TargetResourceId,
    Guid PartyId,
    Guid? ReferenceDocumentId,
    DateTimeOffset OccurredOnUtc,
    string Description);

public interface ITreasuryRepository
{
    Task<TreasuryState> ReadAsync(CancellationToken cancellationToken = default);
    Task<bool> TryCommitAsync(long expectedVersion, TreasuryState nextState, CancellationToken cancellationToken = default);
}

public interface ITreasuryAccountingPort
{
    Task<Guid> PostAsync(TreasuryPostingRequest request, CancellationToken cancellationToken = default);
}

public interface ITreasuryPartyPort
{
    Task<bool> ExistsAsync(Guid partyId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TreasuryPartyDto>> GetAllAsync(CancellationToken cancellationToken = default);
}
