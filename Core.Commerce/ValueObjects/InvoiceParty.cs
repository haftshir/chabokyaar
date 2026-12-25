using Core.Commerce.Exceptions;
using Core.SharedKernel.Ids;

namespace Core.Commerce.ValueObjects;

public sealed record InvoiceParty
{
    private InvoiceParty(PartyId id, string displayName, bool isWalkIn)
    {
        if (id.Value == Guid.Empty || string.IsNullOrWhiteSpace(displayName))
            throw new CommerceDomainException("شناسه و نام طرف‌حساب فاکتور الزامی است.");

        Id = id;
        DisplayName = displayName.Trim();
        IsWalkIn = isWalkIn;
    }

    public PartyId Id { get; }
    public string DisplayName { get; }
    public bool IsWalkIn { get; }

    public static InvoiceParty Named(PartyId id, string displayName) => new(id, displayName, false);

    public static InvoiceParty WalkIn(PartyId publicPartyId) => new(publicPartyId, "رهگذر", true);
}
