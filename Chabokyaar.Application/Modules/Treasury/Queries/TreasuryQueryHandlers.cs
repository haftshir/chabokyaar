using System.Collections.Immutable;
using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Treasury.DTOs;
using Chabokyaar.Application.Modules.Treasury.Ports;

namespace Chabokyaar.Application.Modules.Treasury.Queries;

public sealed class TreasuryQueryHandlers(ITreasuryRepository repository, ITreasuryPartyPort parties) :
    IQueryHandler<GetTreasuryDashboardQuery, TreasuryResult<TreasuryDashboardDto>>,
    IQueryHandler<GetTreasuryAccountsQuery, TreasuryResult<PagedResult<TreasuryResourceDto>>>,
    IQueryHandler<GetTreasuryLedgerQuery, TreasuryResult<PagedResult<TreasuryLedgerRowDto>>>,
    IQueryHandler<GetTreasuryEntryDetailsQuery, TreasuryResult<TreasuryEntryDetailsDto>>,
    IQueryHandler<GetTreasuryTransferHistoryQuery, TreasuryResult<PagedResult<TreasuryTransferRowDto>>>,
    IQueryHandler<GetTreasuryReceiptsPaymentsQuery, TreasuryResult<PagedResult<TreasuryReceiptPaymentRowDto>>>,
    IQueryHandler<GetTreasuryPartiesQuery, TreasuryResult<IReadOnlyList<TreasuryPartyDto>>>
{
    public async Task<TreasuryResult<TreasuryDashboardDto>> HandleAsync(GetTreasuryDashboardQuery query, CancellationToken cancellationToken = default)
    {
        var state = await repository.ReadAsync(cancellationToken);
        var resources = state.Resources.Values.Select(ToDto).ToImmutableArray();
        var entries = state.LedgerEntries.OrderByDescending(item => item.OccurredOnUtc).Take(10).Select(item => ToDto(item)).ToImmutableArray();
        return TreasuryResult<TreasuryDashboardDto>.Success(new(resources.Where(item => item.Kind is TreasuryResourceKind.CashBox or TreasuryResourceKind.BankAccount).Sum(item => item.BalanceRials), resources, entries));
    }

    public async Task<TreasuryResult<PagedResult<TreasuryResourceDto>>> HandleAsync(GetTreasuryAccountsQuery query, CancellationToken cancellationToken = default)
    {
        var state = await repository.ReadAsync(cancellationToken);
        var items = state.Resources.Values.Where(item => item.Kind is not TreasuryResourceKind.PosTerminal and not TreasuryResourceKind.PaymentGateway)
            .Where(item => !query.ActiveOnly || item.IsActive)
            .Where(item => string.IsNullOrWhiteSpace(query.SearchTerm) || item.Title.Contains(query.SearchTerm, StringComparison.OrdinalIgnoreCase) || item.BankName?.Contains(query.SearchTerm, StringComparison.OrdinalIgnoreCase) == true)
            .Select(ToDto).ToArray();
        return TreasuryResult<PagedResult<TreasuryResourceDto>>.Success(new(items, items.Length, 1, items.Length == 0 ? 1 : items.Length));
    }

    public async Task<TreasuryResult<PagedResult<TreasuryLedgerRowDto>>> HandleAsync(GetTreasuryLedgerQuery query, CancellationToken cancellationToken = default)
    {
        var state = await repository.ReadAsync(cancellationToken);
        var partyNames = (await parties.GetAllAsync(cancellationToken)).ToDictionary(item => item.Id, item => item.Name);
        var filtered = state.LedgerEntries.Where(item => !query.ResourceId.HasValue || item.SourceResourceId == query.ResourceId || item.TargetResourceId == query.ResourceId)
            .Where(item => !query.From.HasValue || item.OccurredOnUtc >= query.From).Where(item => !query.To.HasValue || item.OccurredOnUtc <= query.To)
            .Where(item => string.IsNullOrWhiteSpace(query.SearchTerm) || item.Description.Contains(query.SearchTerm, StringComparison.OrdinalIgnoreCase));
        var ordered = filtered.OrderByDescending(item => item.OccurredOnUtc).ToArray();
        var page = ordered.Skip(Math.Max(0, query.PageNumber - 1) * query.PageSize).Take(query.PageSize).Select(item => ToDto(item, state.Resources, partyNames)).ToArray();
        return TreasuryResult<PagedResult<TreasuryLedgerRowDto>>.Success(new(page, ordered.Length, query.PageNumber, query.PageSize));
    }

    public async Task<TreasuryResult<TreasuryEntryDetailsDto>> HandleAsync(GetTreasuryEntryDetailsQuery query, CancellationToken cancellationToken = default)
    {
        var state = await repository.ReadAsync(cancellationToken);
        if (state.LedgerEntries.FirstOrDefault(item => item.Id == query.EntryId) is not { } entry)
            return TreasuryResult<TreasuryEntryDetailsDto>.Failure(new("TREASURY.ENTRY_NOT_FOUND", "سند خزانه پیدا نشد."));
        return TreasuryResult<TreasuryEntryDetailsDto>.Success(new(ToDto(entry), Find(state, entry.SourceResourceId), Find(state, entry.TargetResourceId)));
    }

    public async Task<TreasuryResult<PagedResult<TreasuryTransferRowDto>>> HandleAsync(GetTreasuryTransferHistoryQuery query, CancellationToken cancellationToken = default)
    {
        var state = await repository.ReadAsync(cancellationToken);
        var all = state.LedgerEntries.Where(item => item.Kind == TreasuryEntryKind.Transfer).OrderByDescending(item => item.OccurredOnUtc).ToArray();
        var resources = state.Resources;
        var partyNames = (await parties.GetAllAsync(cancellationToken)).ToDictionary(item => item.Id, item => item.Name);
        var page = all.Skip(Math.Max(0, query.PageNumber - 1) * query.PageSize).Take(query.PageSize).Select(item => new TreasuryTransferRowDto(item.Id, item.SourceResourceId!.Value, item.TargetResourceId!.Value, item.AmountRials, item.PartyId, item.OccurredOnUtc, item.JournalEntryId,
            resources[item.SourceResourceId!.Value].Title, resources[item.TargetResourceId!.Value].Title, partyNames.GetValueOrDefault(item.PartyId, "طرف‌حساب نامشخص"))).ToArray();
        return TreasuryResult<PagedResult<TreasuryTransferRowDto>>.Success(new(page, all.Length, query.PageNumber, query.PageSize));
    }

    public async Task<TreasuryResult<PagedResult<TreasuryReceiptPaymentRowDto>>> HandleAsync(GetTreasuryReceiptsPaymentsQuery query, CancellationToken cancellationToken = default)
    {
        var state = await repository.ReadAsync(cancellationToken);
        var all = state.LedgerEntries.Where(item => item.Kind is TreasuryEntryKind.Receipt or TreasuryEntryKind.Payment)
            .Where(item => !query.Kind.HasValue || item.Kind == query.Kind).Where(item => !query.ResourceId.HasValue || item.SourceResourceId == query.ResourceId || item.TargetResourceId == query.ResourceId)
            .Where(item => !query.PartyId.HasValue || item.PartyId == query.PartyId).Where(item => !query.From.HasValue || item.OccurredOnUtc >= query.From).Where(item => !query.To.HasValue || item.OccurredOnUtc <= query.To)
            .OrderByDescending(item => item.OccurredOnUtc).ToArray();
        var partyNames = (await parties.GetAllAsync(cancellationToken)).ToDictionary(item => item.Id, item => item.Name);
        var page = all.Skip(Math.Max(0, query.PageNumber - 1) * query.PageSize).Take(query.PageSize).Select(item => new TreasuryReceiptPaymentRowDto(item.Id, item.Kind, (item.SourceResourceId ?? item.TargetResourceId)!.Value, item.PartyId, item.AmountRials, item.ReferenceDocumentId, item.OccurredOnUtc, item.JournalEntryId,
            state.Resources[(item.SourceResourceId ?? item.TargetResourceId)!.Value].Title, partyNames.GetValueOrDefault(item.PartyId, "طرف‌حساب نامشخص"))).ToArray();
        return TreasuryResult<PagedResult<TreasuryReceiptPaymentRowDto>>.Success(new(page, all.Length, query.PageNumber, query.PageSize));
    }

    private static TreasuryResourceDto? Find(TreasuryState state, Guid? id) => id.HasValue && state.Resources.TryGetValue(id.Value, out var resource) ? ToDto(resource) : null;
    private static TreasuryResourceDto ToDto(TreasuryResourceSnapshot item) => new(item.Id, item.Kind, item.Title, item.BankName, item.CardNumber, item.AccountNumber, item.Iban, item.BalanceRials, item.LedgerAccountId, item.IsActive, item.IsDefault, item.BankAccountId);
    public async Task<TreasuryResult<IReadOnlyList<TreasuryPartyDto>>> HandleAsync(GetTreasuryPartiesQuery query, CancellationToken cancellationToken = default) => TreasuryResult<IReadOnlyList<TreasuryPartyDto>>.Success(await parties.GetAllAsync(cancellationToken));
    private static TreasuryLedgerRowDto ToDto(TreasuryLedgerEntrySnapshot item, IReadOnlyDictionary<Guid, TreasuryResourceSnapshot>? resources = null, IReadOnlyDictionary<Guid, string>? partyNames = null) => new(item.Id, item.Kind, item.SourceResourceId, item.TargetResourceId, item.PartyId, item.AmountRials, item.OccurredOnUtc, item.BalanceAfterSourceRials, item.BalanceAfterTargetRials, item.JournalEntryId, item.IsReversal, item.OriginalEntryId, item.Description,
        item.SourceResourceId.HasValue && resources?.TryGetValue(item.SourceResourceId.Value, out var source) == true ? source.Title : null,
        item.TargetResourceId.HasValue && resources?.TryGetValue(item.TargetResourceId.Value, out var target) == true ? target.Title : null,
        partyNames?.GetValueOrDefault(item.PartyId));
}
