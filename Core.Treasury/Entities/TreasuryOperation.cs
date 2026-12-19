using Core.SharedKernel;
using Core.SharedKernel.Ids;
using Core.Treasury.Enums;
using Core.Treasury.Exceptions;

namespace Core.Treasury.Entities;

public sealed class TreasuryOperation
{
    public Guid Id { get; }
    public TreasuryOperationType Type { get; }
    public Money Amount { get; }
    public PartyId PartyId { get; }
    public Guid? SourceResourceId { get; }
    public Guid? TargetResourceId { get; }
    public Guid? ReferenceDocumentId { get; }
    public DateTimeOffset OccurredOnUtc { get; }

    private TreasuryOperation(TreasuryOperationType type, Money amount, PartyId partyId,
        Guid? sourceResourceId, Guid? targetResourceId, Guid? referenceDocumentId, DateTimeOffset occurredOnUtc)
    {
        if (amount.Rials <= 0) throw new TreasuryDomainException("مبلغ عملیات باید مثبت باشد.", "TREASURY_OPERATION_AMOUNT_INVALID");
        if (partyId.Value == Guid.Empty) throw new TreasuryDomainException("طرف‌حساب عملیات اجباری است.", "TREASURY_OPERATION_PARTY_REQUIRED");
        Id = Guid.NewGuid();
        Type = type;
        Amount = amount;
        PartyId = partyId;
        SourceResourceId = sourceResourceId;
        TargetResourceId = targetResourceId;
        ReferenceDocumentId = referenceDocumentId;
        OccurredOnUtc = occurredOnUtc;
    }

    public static TreasuryOperation Receive(Money amount, PartyId partyId, Guid? targetResourceId = null, Guid? referenceDocumentId = null, DateTimeOffset? occurredOnUtc = null) =>
        new(TreasuryOperationType.Receipt, amount, partyId, null, targetResourceId, referenceDocumentId, occurredOnUtc ?? DateTimeOffset.UtcNow);

    public static TreasuryOperation Pay(Money amount, PartyId partyId, Guid? sourceResourceId = null, Guid? referenceDocumentId = null, DateTimeOffset? occurredOnUtc = null) =>
        new(TreasuryOperationType.Payment, amount, partyId, sourceResourceId, null, referenceDocumentId, occurredOnUtc ?? DateTimeOffset.UtcNow);

    public static TreasuryOperation Transfer(Money amount, PartyId partyId, Guid sourceResourceId, Guid targetResourceId, DateTimeOffset? occurredOnUtc = null) =>
        new(TreasuryOperationType.Transfer, amount, partyId, sourceResourceId, targetResourceId, null, occurredOnUtc ?? DateTimeOffset.UtcNow);
}
