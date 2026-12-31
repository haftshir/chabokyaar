using Core.Accounting.Entities;
using Core.Accounting.Enums;
using Core.Accounting.Exceptions;
using Core.Accounting.Services;
using Core.SharedKernel;
using Core.SharedKernel.Ids;

namespace Core.UnitTests.Accounting;

public sealed class OwnerAccountingTests
{
    [Fact]
    public void OwnerEntriesUseSeparateEquityAccountsAndAreBalanced()
    {
        var defaults = AccountingDefaults.Create();
        var year = FiscalYear.Create("Year", new DateOnly(2026, 1, 1));
        var resource = LedgerAccountId.New();
        var contributionId = Guid.NewGuid();
        var withdrawalId = Guid.NewGuid();
        var contribution = OwnerAccounting.CreateContribution(year, year.StartDate, contributionId, resource, Money.FromRials(100m), defaults);
        var withdrawal = OwnerAccounting.CreateWithdrawal(year, year.StartDate, withdrawalId, resource, Money.FromRials(30m), defaults);

        Assert.Equal(contributionId, contribution.ReferenceDocumentId);
        Assert.Equal(withdrawalId, withdrawal.ReferenceDocumentId);
        Assert.Equal(100m, contribution.TotalDebitRials);
        Assert.Equal(100m, contribution.TotalCreditRials);
        Assert.Equal(30m, withdrawal.TotalDebitRials);
        Assert.Equal(30m, withdrawal.TotalCreditRials);
        Assert.Contains(contribution.Lines, line => line.AccountId == defaults.Accounts[SystemAccountKind.OwnerContribution].Id);
        Assert.Contains(withdrawal.Lines, line => line.AccountId == defaults.Accounts[SystemAccountKind.OwnerWithdrawal].Id);
        Assert.Equal(AccountType.Equity, defaults.Accounts[SystemAccountKind.OwnerContribution].Type);
        Assert.Equal(AccountType.Equity, defaults.Accounts[SystemAccountKind.OwnerWithdrawal].Type);
        contribution.Post(year);
        withdrawal.Post(year);
    }

    [Fact]
    public void WithdrawalWarningDistinguishesExcessAndUnavailableEquity()
    {
        var amount = Money.FromRials(100m);
        Assert.Equal(OwnerWithdrawalWarning.ExceedsEquity, OwnerAccounting.AssessWithdrawal(amount, Money.FromRials(90m)));
        Assert.Equal(OwnerWithdrawalWarning.None, OwnerAccounting.AssessWithdrawal(amount, amount));
        Assert.Equal(OwnerWithdrawalWarning.EquityUnavailable, OwnerAccounting.AssessWithdrawal(amount, null));
        Assert.Throws<AccountingDomainException>(() => OwnerAccounting.AssessWithdrawal(Money.Zero, amount));
    }

    [Fact]
    public void OwnerEntryRejectsInvalidInputAndClosedYear()
    {
        var defaults = AccountingDefaults.Create();
        var year = FiscalYear.Create("Year", new DateOnly(2026, 1, 1));
        Assert.Throws<AccountingDomainException>(() => OwnerAccounting.CreateWithdrawal(year, year.StartDate, Guid.Empty, LedgerAccountId.New(), Money.FromRials(10m), defaults));
        year.Close();
        Assert.Throws<AccountingDomainException>(() => OwnerAccounting.CreateContribution(year, year.StartDate, Guid.NewGuid(), LedgerAccountId.New(), Money.FromRials(10m), defaults));
    }
}
