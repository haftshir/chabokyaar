using Core.SharedKernel.Ids;
using Core.Treasury.Enums;

namespace Core.Treasury.Entities;

public sealed record ChequeStatusHistory(
    ChequeStatus From,
    ChequeStatus To,
    string Reason,
    string User,
    DateTimeOffset OccurredOnUtc,
    LedgerAccountId? JournalEntryId,
    PartyId? EndorsedToPartyId = null)
{
    public Guid? JournalEntryGuid => JournalEntryId?.Value;
}
