using Core.SharedKernel;
using Core.SharedKernel.Ids;
using Core.Treasury.Enums;
using Core.Treasury.Exceptions;
using Core.Treasury.ValueObjects;

namespace Core.Treasury.Entities;

public sealed class TreasuryOperation
{
    public Guid Id { get; }
    public TreasuryOperationType Type { get; }
    public Money Amount { get; }
    public PartyId? PartyId { get; }
    public Guid? SourceResourceId { get; }
    public Guid? TargetResourceId { get; }
    public Guid? ReferenceDocumentId { get; }
    public DateTimeOffset OccurredOnUtc { get; }
    public PaymentDetails? PaymentDetails { get; }

    private TreasuryOperation(TreasuryOperationType type, Money amount, PartyId? partyId,
        Guid? sourceResourceId, Guid? targetResourceId, Guid? referenceDocumentId, DateTimeOffset occurredOnUtc, PaymentDetails? paymentDetails = null)
    {
        if (amount.Rials <= 0) throw new TreasuryDomainException("مبلغ عملیات باید مثبت باشد.", "TREASURY_OPERATION_AMOUNT_INVALID");
        if (type != TreasuryOperationType.Transfer && (partyId is null || partyId.Value.Value == Guid.Empty)) throw new TreasuryDomainException("طرف‌حساب عملیات اجباری است.", "TREASURY_OPERATION_PARTY_REQUIRED");
        if (type != TreasuryOperationType.Transfer && paymentDetails is null)
            throw new TreasuryDomainException("روش دریافت یا پرداخت اجباری است.", "TREASURY_PAYMENT_METHOD_REQUIRED");
        if (type == TreasuryOperationType.Transfer && (sourceResourceId is null || sourceResourceId == Guid.Empty || targetResourceId is null || targetResourceId == Guid.Empty || sourceResourceId == targetResourceId))
            throw new TreasuryDomainException("مبدأ و مقصد انتقال باید معتبر و متفاوت باشند.", "TREASURY_TRANSFER_RESOURCES_INVALID");
        if (paymentDetails is not null && paymentDetails.ResourceId != (type == TreasuryOperationType.Receipt ? targetResourceId : sourceResourceId))
            throw new TreasuryDomainException("منبع روش پرداخت با منبع عملیات یکسان نیست.", "TREASURY_PAYMENT_RESOURCE_MISMATCH");
        Id = Guid.NewGuid();
        Type = type;
        Amount = amount;
        PartyId = partyId;
        SourceResourceId = sourceResourceId;
        TargetResourceId = targetResourceId;
        ReferenceDocumentId = referenceDocumentId;
        OccurredOnUtc = occurredOnUtc;
        PaymentDetails = paymentDetails;
    }

    public static TreasuryOperation Receive(Money amount, PartyId partyId, Guid? targetResourceId = null, Guid? referenceDocumentId = null, DateTimeOffset? occurredOnUtc = null, PaymentDetails? paymentDetails = null) =>
        new(TreasuryOperationType.Receipt, amount, partyId, null, targetResourceId, referenceDocumentId, occurredOnUtc ?? DateTimeOffset.UtcNow, paymentDetails);

    public static TreasuryOperation Pay(Money amount, PartyId partyId, Guid? sourceResourceId = null, Guid? referenceDocumentId = null, DateTimeOffset? occurredOnUtc = null, PaymentDetails? paymentDetails = null) =>
        new(TreasuryOperationType.Payment, amount, partyId, sourceResourceId, null, referenceDocumentId, occurredOnUtc ?? DateTimeOffset.UtcNow, paymentDetails);

    public static TreasuryOperation Transfer(Money amount, PartyId partyId, Guid sourceResourceId, Guid targetResourceId, DateTimeOffset? occurredOnUtc = null) =>
        Transfer(amount, sourceResourceId, targetResourceId, occurredOnUtc);

    public static TreasuryOperation Transfer(Money amount, Guid sourceResourceId, Guid targetResourceId, DateTimeOffset? occurredOnUtc = null) =>
        new(TreasuryOperationType.Transfer, amount, null, sourceResourceId, targetResourceId, null, occurredOnUtc ?? DateTimeOffset.UtcNow);
}
