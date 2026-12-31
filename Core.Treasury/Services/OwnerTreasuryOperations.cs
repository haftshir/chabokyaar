using Core.SharedKernel;
using Core.Treasury.Entities;

namespace Core.Treasury.Services;

public static class OwnerTreasuryOperations
{
    public static OwnerMovement Withdraw(CashBox source, Money amount, DateTimeOffset occurredOn)
    {
        var movement = OwnerMovement.Create(OwnerMovementKind.Withdrawal, source.Id.Value, amount, occurredOn);
        source.WithdrawForOwner(amount);
        return movement;
    }

    public static OwnerMovement Withdraw(BankAccount source, Money amount, DateTimeOffset occurredOn)
    {
        var movement = OwnerMovement.Create(OwnerMovementKind.Withdrawal, source.Id.Value, amount, occurredOn);
        source.WithdrawForOwner(amount);
        return movement;
    }

    public static OwnerMovement Contribute(CashBox target, Money amount, DateTimeOffset occurredOn)
    {
        var movement = OwnerMovement.Create(OwnerMovementKind.Contribution, target.Id.Value, amount, occurredOn);
        target.ReceiveFromOwner(amount);
        return movement;
    }

    public static OwnerMovement Contribute(BankAccount target, Money amount, DateTimeOffset occurredOn)
    {
        var movement = OwnerMovement.Create(OwnerMovementKind.Contribution, target.Id.Value, amount, occurredOn);
        target.ReceiveFromOwner(amount);
        return movement;
    }
}
