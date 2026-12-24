using Chabokyaar.Application.Modules.Treasury.DTOs;

namespace Chabokyaar.Application.Modules.Treasury.Queries;

public sealed record GetTreasuryDashboardQuery;
public sealed record GetTreasuryAccountsQuery(string? SearchTerm = null, bool ActiveOnly = false);
public sealed record GetTreasuryLedgerQuery(
    Guid? ResourceId = null,
    DateTimeOffset? From = null,
    DateTimeOffset? To = null,
    string? SearchTerm = null,
    int PageNumber = 1,
    int PageSize = 25);
public sealed record GetTreasuryEntryDetailsQuery(Guid EntryId);
public sealed record GetTreasuryTransferHistoryQuery(int PageNumber = 1, int PageSize = 25);
public sealed record GetTreasuryReceiptsPaymentsQuery(
    TreasuryEntryKind? Kind = null,
    Guid? ResourceId = null,
    Guid? PartyId = null,
    DateTimeOffset? From = null,
    DateTimeOffset? To = null,
    int PageNumber = 1,
    int PageSize = 25);
public sealed record GetTreasuryPartiesQuery;
