using Core.SharedKernel;
using Core.SharedKernel.Ids;
using Core.Treasury.Entities;
using Core.Treasury.Exceptions;
using Core.Treasury.Services;

namespace Core.UnitTests.Treasury;

public sealed class OwnerTreasuryTests
{
    [Fact]
    public void ContributionsAndWithdrawalsChangeOnlyTheirSelectedResource()
    {
        var cash = CashBox.Create("Cash", Money.FromRials(100m), LedgerAccountId.New());
        var bank = BankAccount.Create("Bank", "Account", "6037991234567890", LedgerAccountId.New());
        var date = DateTimeOffset.UtcNow;

        var contribution = OwnerTreasuryOperations.Contribute(bank, Money.FromRials(80m), date);
        var withdrawal = OwnerTreasuryOperations.Withdraw(cash, Money.FromRials(30m), date);

        Assert.Equal(70m, cash.Balance.Rials);
        Assert.Equal(80m, bank.Balance.Rials);
        Assert.Equal(OwnerMovementKind.Contribution, contribution.Kind);
        Assert.Equal(bank.Id.Value, contribution.ResourceId);
        Assert.Equal(OwnerMovementKind.Withdrawal, withdrawal.Kind);
        Assert.Equal(cash.Id.Value, withdrawal.ResourceId);
        Assert.NotEqual(contribution.Id, withdrawal.Id);
    }

    [Fact]
    public void InvalidMovementsLeaveResourceUnchanged()
    {
        var cash = CashBox.Create("Cash", Money.FromRials(100m), LedgerAccountId.New());
        Assert.Throws<TreasuryDomainException>(() => OwnerTreasuryOperations.Withdraw(cash, Money.FromRials(101m), DateTimeOffset.UtcNow));
        Assert.Throws<TreasuryDomainException>(() => OwnerTreasuryOperations.Contribute(cash, Money.FromRials(10m), default));
        cash.Deactivate();
        Assert.Throws<TreasuryDomainException>(() => OwnerTreasuryOperations.Contribute(cash, Money.FromRials(10m), DateTimeOffset.UtcNow));
        Assert.Equal(100m, cash.Balance.Rials);
    }

    [Fact]
    public void OpeningProjectionPreservesReferenceAndDoesNotChangeBalance()
    {
        var cash = CashBox.Create("Cash", Money.FromRials(100m), LedgerAccountId.New());
        var reference = Guid.NewGuid();
        var movement = OwnerMovement.FromOpening(reference, cash.Id.Value, Money.FromRials(100m), DateTimeOffset.UtcNow);

        Assert.Equal(OwnerMovementKind.OpeningContribution, movement.Kind);
        Assert.Equal(reference, movement.Id);
        Assert.Equal(reference, movement.OpeningReferenceId);
        Assert.Equal(100m, cash.Balance.Rials);
        Assert.Throws<TreasuryDomainException>(() => OwnerMovement.FromOpening(Guid.Empty, cash.Id.Value, Money.FromRials(100m), DateTimeOffset.UtcNow));
    }
}
