using Core.Accounting.Entities;
using Core.Accounting.Enums;
using Core.Accounting.Exceptions;
using Core.Accounting.Services;
using Core.SharedKernel.Ids;

namespace Core.UnitTests.Accounting;

public sealed class AccountingDomainTests
{
    [Fact]
    public void PostedEntryRequiresBalancedDebitsAndCredits()
    {
        var year = FiscalYear.Create("۱۴۰۵", new DateOnly(2026, 3, 21));
        var entry = JournalEntry.Create(year, new DateOnly(2026, 4, 1), "فروش نقدی");
        entry.AddLine(JournalLine.Debit(1, LedgerAccountId.New(), 100m));
        entry.AddLine(JournalLine.Credit(2, LedgerAccountId.New(), 90m));

        Assert.Throws<AccountingDomainException>(() => entry.Post(year));
        Assert.Equal(JournalEntryStatus.Draft, entry.Status);
    }

    [Fact]
    public void ClosedFiscalYearRejectsNewEntryAndPosting()
    {
        var year = FiscalYear.Create("۱۴۰۵", new DateOnly(2026, 3, 21));
        year.Close();

        Assert.Throws<AccountingDomainException>(() => JournalEntry.Create(year, new DateOnly(2026, 4, 1), "سند"));
    }

    [Fact]
    public void PostedEntryCannotBeChanged()
    {
        var year = FiscalYear.Create("۱۴۰۵", new DateOnly(2026, 3, 21));
        var entry = JournalEntry.Create(year, new DateOnly(2026, 4, 1), "سرمایه‌گذاری");
        entry.AddLine(JournalLine.Debit(1, LedgerAccountId.New(), 100m));
        entry.AddLine(JournalLine.Credit(2, LedgerAccountId.New(), 100m));
        entry.Post(year);

        Assert.Throws<AccountingDomainException>(() => entry.AddLine(JournalLine.Debit(3, LedgerAccountId.New(), 1m)));
        Assert.Throws<AccountingDomainException>(() => entry.Post(year));
    }

    [Fact]
    public void DefaultsContainSystemAccountsAndExtensibleExpenseCategories()
    {
        var defaults = AccountingDefaults.Create();

        Assert.All(defaults.Accounts.Values, account => Assert.True(account.IsSystem));
        Assert.Contains(defaults.ExpenseCategories, category => category.IsSystem);
        var custom = defaults.AddExpenseCategory("EXP-TRAVEL", "هزینه سفر");
        Assert.False(custom.IsSystem);
        Assert.Contains(custom, defaults.ExpenseCategories);
    }
}
