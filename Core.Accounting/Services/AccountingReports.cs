using Core.Accounting.Entities;
using Core.Accounting.Enums;
using Core.SharedKernel;

namespace Core.Accounting.Services;

public sealed record AccountingProfitReport(Money NetSales, Money CostOfGoodsSold, Money Expenses, Money NetProfit);

public static class AccountingReports
{
    public static AccountingProfitReport CalculateProfit(IEnumerable<JournalEntry> entries, AccountingDefaults defaults)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(defaults);

        var posted = entries.Where(entry => entry.Status is JournalEntryStatus.Posted or JournalEntryStatus.Reversed or JournalEntryStatus.Adjusted).ToList();
        var revenue = Amount(defaults.Accounts[SystemAccountKind.SalesRevenue], posted, AccountNature.Credit);
        var discounts = Amount(defaults.Accounts[SystemAccountKind.SalesDiscount], posted, AccountNature.Debit);
        var returns = Amount(defaults.Accounts[SystemAccountKind.SalesReturn], posted, AccountNature.Debit);
        var cogs = Amount(defaults.Accounts[SystemAccountKind.CostOfGoodsSold], posted, AccountNature.Debit);
        var expenses = Money.FromRials(defaults.AllAccounts
            .Where(account => account.Type == AccountType.Expense)
            .Sum(account => Amount(account, posted, AccountNature.Debit).Rials));
        var netSales = revenue - discounts - returns;
        return new AccountingProfitReport(netSales, cogs, expenses, netSales - cogs - expenses);
    }

    private static Money Amount(Account account, IEnumerable<JournalEntry> entries, AccountNature nature)
    {
        var amount = entries.SelectMany(entry => entry.Lines)
            .Where(line => line.AccountId == account.Id)
            .Sum(line => nature == AccountNature.Debit
                ? line.DebitRials - line.CreditRials
                : line.CreditRials - line.DebitRials);
        return Money.FromRials(amount);
    }
}
