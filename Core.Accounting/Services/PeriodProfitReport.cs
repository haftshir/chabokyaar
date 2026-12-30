using Core.Accounting.Exceptions;
using Core.SharedKernel;

namespace Core.Accounting.Services;

public enum ProfitTransactionKind
{
    Sale,
    SaleReturn
}

public enum ProfitExpenseKind
{
    Expense,
    Reversal
}

public sealed record ProfitTransaction
{
    public DateOnly Date { get; }
    public ProfitTransactionKind Kind { get; }
    public Money FinalAmount { get; }
    public Money HistoricalCost { get; }
    public bool IsPosted { get; }

    public ProfitTransaction(DateOnly date, ProfitTransactionKind kind, Money finalAmount, Money historicalCost, bool isPosted)
    {
        if (date == default || !Enum.IsDefined(kind) || finalAmount.Rials < 0m || historicalCost.Rials < 0m)
            throw new AccountingDomainException("اطلاعات فروش یا مرجوعی گزارش سود نامعتبر است.");
        Date = date;
        Kind = kind;
        FinalAmount = finalAmount;
        HistoricalCost = historicalCost;
        IsPosted = isPosted;
    }
}

public sealed record ProfitExpense
{
    public DateOnly Date { get; }
    public string Category { get; }
    public Money Amount { get; }
    public bool IsPosted { get; }
    public ProfitExpenseKind Kind { get; }

    public ProfitExpense(DateOnly date, string category, Money amount, bool isPosted, ProfitExpenseKind kind = ProfitExpenseKind.Expense)
    {
        if (date == default || string.IsNullOrWhiteSpace(category) || amount.Rials < 0m || !Enum.IsDefined(kind))
            throw new AccountingDomainException("اطلاعات هزینهٔ گزارش سود نامعتبر است.");
        Date = date;
        Category = category.Trim();
        Amount = amount;
        IsPosted = isPosted;
        Kind = kind;
    }
}

public sealed record PeriodProfitReport(
    DateOnly From,
    DateOnly To,
    decimal CurrentTaxRatePercent,
    Money NetSalesAfterTax,
    Money HistoricalCost,
    Money GrossProfit,
    IReadOnlyDictionary<string, Money> ExpensesByCategory,
    Money NetProfit)
{
    public string TaxRateWarning => "گزارش با نرخ مالیات فعلی محاسبه شده و با تغییر نرخ ممکن است دقیق نباشد.";
}

public static class PeriodProfitCalculator
{
    public static PeriodProfitReport Calculate(DateOnly from, DateOnly to, decimal currentTaxRatePercent,
        IEnumerable<ProfitTransaction> transactions, IEnumerable<ProfitExpense> expenses)
    {
        ArgumentNullException.ThrowIfNull(transactions);
        ArgumentNullException.ThrowIfNull(expenses);
        if (from == default || to == default || from > to)
            throw new AccountingDomainException("بازهٔ گزارش سود نامعتبر است.");
        if (currentTaxRatePercent is < 0m or > 100m)
            throw new AccountingDomainException("نرخ مالیات گزارش باید بین صفر و صد باشد.");

        var includedTransactions = transactions.Where(item => item.IsPosted && item.Date >= from && item.Date <= to).ToArray();
        var netSales = includedTransactions.Sum(item => Sign(item.Kind) * item.FinalAmount.Rials);
        var cost = includedTransactions.Sum(item => Sign(item.Kind) * item.HistoricalCost.Rials);
        var afterTax = netSales * (1m - currentTaxRatePercent / 100m);
        var grossProfit = afterTax - cost;
        var expenseGroups = expenses
            .Where(item => item.IsPosted && item.Date >= from && item.Date <= to)
            .GroupBy(item => item.Category, StringComparer.Ordinal)
            .ToDictionary(group => group.Key,
                group => Money.FromRials(group.Sum(item => item.Kind == ProfitExpenseKind.Expense ? item.Amount.Rials : -item.Amount.Rials)),
                StringComparer.Ordinal);
        var totalExpenses = expenseGroups.Values.Sum(amount => amount.Rials);

        return new PeriodProfitReport(from, to, currentTaxRatePercent, Money.FromRials(afterTax),
            Money.FromRials(cost), Money.FromRials(grossProfit),
            new System.Collections.ObjectModel.ReadOnlyDictionary<string, Money>(expenseGroups),
            Money.FromRials(grossProfit - totalExpenses));
    }

    private static decimal Sign(ProfitTransactionKind kind) => kind == ProfitTransactionKind.Sale ? 1m : -1m;
}
