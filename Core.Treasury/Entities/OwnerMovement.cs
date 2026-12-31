using Core.SharedKernel;
using Core.Treasury.Exceptions;

namespace Core.Treasury.Entities;

public enum OwnerMovementKind
{
    Contribution,
    Withdrawal,
    OpeningContribution
}

public sealed record OwnerMovement
{
    public Guid Id { get; }
    public OwnerMovementKind Kind { get; }
    public Guid ResourceId { get; }
    public Money Amount { get; }
    public DateTimeOffset OccurredOn { get; }
    public Guid? OpeningReferenceId { get; }

    private OwnerMovement(Guid id, OwnerMovementKind kind, Guid resourceId, Money amount,
        DateTimeOffset occurredOn, Guid? openingReferenceId)
    {
        if (id == Guid.Empty || resourceId == Guid.Empty || amount.Rials <= 0m || occurredOn == default)
            throw new TreasuryDomainException("مشخصات گردش مالک نامعتبر است.", "TREASURY_OWNER_MOVEMENT_INVALID");
        Id = id;
        Kind = kind;
        ResourceId = resourceId;
        Amount = amount;
        OccurredOn = occurredOn;
        OpeningReferenceId = openingReferenceId;
    }

    internal static OwnerMovement Create(OwnerMovementKind kind, Guid resourceId, Money amount, DateTimeOffset occurredOn) =>
        new(Guid.NewGuid(), kind, resourceId, amount, occurredOn, null);

    public static OwnerMovement FromOpening(Guid openingReferenceId, Guid resourceId, Money amount, DateTimeOffset occurredOn) =>
        new(openingReferenceId, OwnerMovementKind.OpeningContribution, resourceId, amount, occurredOn, openingReferenceId);
}
