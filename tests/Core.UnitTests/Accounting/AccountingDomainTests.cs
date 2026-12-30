using Core.Accounting.Entities;
using Core.Accounting.Enums;
using Core.Accounting.Exceptions;
using Core.Accounting.Services;
using Core.SharedKernel;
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

    [Fact]
    public void TreasuryResourceSubAccountIsCreatedAutomaticallyAndIsIdempotent()
    {
        var defaults = AccountingDefaults.Create();
        var resourceId = Guid.NewGuid();

        var first = defaults.AddTreasuryResourceSubAccount(resourceId, "صندوق شعبه", SystemAccountKind.Cash);
        var second = defaults.AddTreasuryResourceSubAccount(resourceId, "صندوق شعبه", SystemAccountKind.Cash);

        Assert.Equal(first.Id, second.Id);
        Assert.Equal(defaults.Accounts[SystemAccountKind.Cash].Id, first.ParentAccountId);
        Assert.Equal(resourceId, first.ExternalResourceId);
        Assert.Throws<AccountingDomainException>(() =>
            defaults.AddTreasuryResourceSubAccount(Guid.NewGuid(), "حساب نامعتبر", SystemAccountKind.SalesRevenue));
    }

    [Fact]
    public void FiscalYearUsesLeapYearAwareTwelveMonthBoundaryAndCannotCloseTwice()
    {
        var year = FiscalYear.Create("سال", new DateOnly(2024, 2, 29));

        Assert.Equal(new DateOnly(2025, 2, 27), year.EndDate);
        year.Close();
        Assert.Throws<AccountingDomainException>(() => year.Close());
    }

    [Fact]
    public void JournalEntryRejectsDuplicateLineNumbersAndInvalidLines()
    {
        var year = FiscalYear.Create("سال", new DateOnly(2026, 3, 21));
        var entry = JournalEntry.Create(year, year.StartDate, "سند");
        entry.AddLine(JournalLine.Debit(1, LedgerAccountId.New(), 100m));

        Assert.Throws<AccountingDomainException>(() => entry.AddLine(JournalLine.Credit(1, LedgerAccountId.New(), 100m)));
        Assert.Throws<AccountingDomainException>(() => JournalLine.Debit(2, LedgerAccountId.New(), 0m));
        Assert.Throws<AccountingDomainException>(() => JournalLine.Credit(2, LedgerAccountId.New(), -1m));
    }

    [Fact]
    public void ReversalCreatesBalancedReferencedEntryAndLocksOriginal()
    {
        var year = FiscalYear.Create("سال", new DateOnly(2026, 3, 21));
        var original = JournalEntry.Create(year, year.StartDate, "سند اصلی");
        var debitAccount = LedgerAccountId.New();
        var creditAccount = LedgerAccountId.New();
        original.AddLine(JournalLine.Debit(1, debitAccount, 100m));
        original.AddLine(JournalLine.Credit(2, creditAccount, 100m));
        original.Post(year);

        var reversal = original.CreateReversal(year, year.StartDate.AddDays(1), "معکوس سند");

        Assert.Equal(JournalEntryStatus.Posted, original.Status);
        Assert.Equal(original.Id, reversal.ReferenceDocumentId);
        Assert.Equal(100m, reversal.TotalDebitRials);
        Assert.Equal(100m, reversal.TotalCreditRials);
        reversal.Post(year);
        Assert.Equal(JournalEntryStatus.Reversed, original.Status);
        Assert.Throws<AccountingDomainException>(() => original.AddLine(JournalLine.Debit(3, debitAccount, 1m)));
    }

    [Fact]
    public void AdjustmentReferencesOriginalAndCopiesOppositeLines()
    {
        var year = FiscalYear.Create("سال", new DateOnly(2026, 3, 21));
        var original = JournalEntry.Create(year, year.StartDate, "سند اصلی");
        original.AddLine(JournalLine.Debit(1, LedgerAccountId.New(), 250m));
        original.AddLine(JournalLine.Credit(2, LedgerAccountId.New(), 250m));
        original.Post(year);

        var adjustment = JournalEntry.CreateAdjustment(original, year, year.StartDate.AddDays(1), "تعدیل");

        Assert.Equal(JournalEntryStatus.Posted, original.Status);
        Assert.Equal(original.Id, adjustment.ReferenceDocumentId);
        Assert.Equal(250m, adjustment.TotalDebitRials);
        Assert.Equal(250m, adjustment.TotalCreditRials);
        adjustment.Post(year);
        Assert.Equal(JournalEntryStatus.Adjusted, original.Status);
        Assert.Throws<AccountingDomainException>(() => JournalEntry.CreateAdjustment(original, year, year.StartDate, "تعدیل دوم"));
    }

    [Fact]
    public void PartyBalanceTracksReceivableAndPayableSeparately()
    {
        var balance = new PartyBalance(PartyId.New());
        balance.AddReceivable(500m);
        balance.AddPayable(300m);
        balance.ApplyReceivablePayment(200m);
        balance.ApplyPayablePayment(100m);

        Assert.Equal(300m, balance.Receivable.Rials);
        Assert.Equal(200m, balance.Payable.Rials);
        Assert.Throws<AccountingDomainException>(() => balance.ReduceReceivable(301m));
        Assert.Throws<AccountingDomainException>(() => balance.AddPayable(-1m));
    }

    [Fact]
    public void OverpaymentCreatesOppositeBalanceAndMarketSummaryKeepsBothSides()
    {
        var first = new PartyBalance(PartyId.New());
        first.AddReceivable(100m);
        first.ApplyReceivablePayment(150m);
        var second = new PartyBalance(PartyId.New());
        second.AddReceivable(200m);
        second.AddPayable(25m);

        var summary = PartyBalanceSummary.Create([first, second]);

        Assert.Equal(0m, first.Receivable.Rials);
        Assert.Equal(50m, first.Payable.Rials);
        Assert.Equal(200m, summary.Receivable.Rials);
        Assert.Equal(75m, summary.Payable.Rials);
        Assert.Equal(125m, summary.NetReceivable.Rials);
        Assert.Throws<AccountingDomainException>(() => PartyBalanceSummary.Create([first, first]));
    }

    [Fact]
    public void PeriodProfitUsesCurrentRateHistoricalCostAndReturnDate()
    {
        var from = new DateOnly(2026, 12, 1);
        var to = new DateOnly(2026, 12, 31);
        var transactions = new[]
        {
            new ProfitTransaction(from, ProfitTransactionKind.Sale, Money.FromRials(9_319_500m), Money.FromRials(4_500_000m), true),
            new ProfitTransaction(to.AddDays(1), ProfitTransactionKind.SaleReturn, Money.FromRials(1_000m), Money.FromRials(500m), true),
            new ProfitTransaction(from, ProfitTransactionKind.Sale, Money.FromRials(1_000m), Money.Zero, false)
        };
        var expenses = new[] { new ProfitExpense(to, "برق", Money.FromRials(100_000m), true) };

        var report = PeriodProfitCalculator.Calculate(from, to, 9m, transactions, expenses);

        Assert.Equal(8_480_745m, report.NetSalesAfterTax.Rials);
        Assert.Equal(3_980_745m, report.GrossProfit.Rials);
        Assert.Equal(3_880_745m, report.NetProfit.Rials);
        Assert.Equal(100_000m, report.ExpensesByCategory["برق"].Rials);
        Assert.Throws<AccountingDomainException>(() => PeriodProfitCalculator.Calculate(from, to, 101m, transactions, expenses));
    }

    [Fact]
    public void ReversalHasNoEffectUntilPostedAndCancelsOriginalProfitAfterPosting()
    {
        var defaults = AccountingDefaults.Create();
        var year = FiscalYear.Create("سال", new DateOnly(2026, 3, 21));
        var original = CreatePosted(year, defaults.Accounts[SystemAccountKind.AccountsReceivable].Id,
            defaults.Accounts[SystemAccountKind.SalesRevenue].Id, 100m);
        var reversal = original.CreateReversal(year, year.StartDate.AddDays(1), "اصلاح");

        Assert.Equal(100m, AccountingReports.CalculateProfit([original, reversal], defaults).NetSales.Rials);
        reversal.Post(year);
        Assert.Equal(0m, AccountingReports.CalculateProfit([original, reversal], defaults).NetSales.Rials);
    }

    [Fact]
    public void JournalCannotBePostedAgainstAnotherFiscalYear()
    {
        var year = FiscalYear.Create("اول", new DateOnly(2026, 1, 1));
        var another = FiscalYear.Create("دوم", new DateOnly(2026, 1, 1));
        var entry = JournalEntry.Create(year, year.StartDate, "سند");
        entry.AddLine(JournalLine.Debit(1, LedgerAccountId.New(), 10m));
        entry.AddLine(JournalLine.Credit(2, LedgerAccountId.New(), 10m));

        Assert.Throws<AccountingDomainException>(() => entry.Post(another));
        Assert.Equal(JournalEntryStatus.Draft, entry.Status);
    }

    [Fact]
    public void ReportIncludesReturnAndExpenseCorrectionInTheirOwnPeriod()
    {
        var date = new DateOnly(2026, 12, 10);
        var transactions = new[] { new ProfitTransaction(date, ProfitTransactionKind.SaleReturn, Money.FromRials(100m), Money.FromRials(40m), true) };
        var expenses = new[]
        {
            new ProfitExpense(date, "اجاره", Money.FromRials(50m), true),
            new ProfitExpense(date, "اجاره", Money.FromRials(20m), true, ProfitExpenseKind.Reversal)
        };

        var report = PeriodProfitCalculator.Calculate(date, date, 10m, transactions, expenses);

        Assert.Equal(-90m, report.NetSalesAfterTax.Rials);
        Assert.Equal(-50m, report.GrossProfit.Rials);
        Assert.Equal(30m, report.ExpensesByCategory["اجاره"].Rials);
        Assert.Equal(-80m, report.NetProfit.Rials);
        Assert.NotEmpty(report.TaxRateWarning);
    }

    [Fact]
    public void CompetingReversalCannotBePostedAfterOriginalIsReversed()
    {
        var year = FiscalYear.Create("سال", new DateOnly(2026, 1, 1));
        var original = CreatePosted(year, LedgerAccountId.New(), LedgerAccountId.New(), 100m);
        var first = original.CreateReversal(year, year.StartDate, "اول");
        var second = original.CreateReversal(year, year.StartDate, "دوم");

        first.Post(year);

        Assert.Throws<AccountingDomainException>(() => second.Post(year));
        Assert.Equal(JournalEntryStatus.Draft, second.Status);
    }

    [Fact]
    public void ProfitReportUsesOnlyPostedEntriesAndSeparatesNetSalesCostsAndExpenses()
    {
        var defaults = AccountingDefaults.Create();
        var customExpense = defaults.AddExpenseCategory("EXP-TRAVEL", "سفر");
        var year = FiscalYear.Create("سال", new DateOnly(2026, 3, 21));
        var entries = new List<JournalEntry>
        {
            CreatePosted(year, defaults.Accounts[SystemAccountKind.AccountsReceivable].Id,
                defaults.Accounts[SystemAccountKind.SalesRevenue].Id, 1_000m),
            CreatePosted(year, defaults.Accounts[SystemAccountKind.SalesDiscount].Id,
                defaults.Accounts[SystemAccountKind.AccountsReceivable].Id, 100m),
            CreatePosted(year, defaults.Accounts[SystemAccountKind.SalesReturn].Id,
                defaults.Accounts[SystemAccountKind.AccountsReceivable].Id, 50m),
            CreatePosted(year, defaults.Accounts[SystemAccountKind.CostOfGoodsSold].Id,
                defaults.Accounts[SystemAccountKind.Inventory].Id, 400m),
            CreatePosted(year, customExpense.ExpenseAccountId,
                defaults.Accounts[SystemAccountKind.Cash].Id, 150m)
        };
        var draft = JournalEntry.Create(year, year.StartDate, "پیش‌نویس");
        draft.AddLine(JournalLine.Credit(1, defaults.Accounts[SystemAccountKind.SalesRevenue].Id, 999m));
        entries.Add(draft);

        var report = AccountingReports.CalculateProfit(entries, defaults);

        Assert.Equal(850m, report.NetSales.Rials);
        Assert.Equal(400m, report.CostOfGoodsSold.Rials);
        Assert.Equal(150m, report.Expenses.Rials);
        Assert.Equal(300m, report.NetProfit.Rials);
    }

    [Fact]
    public void AutoPostingMapperBuildsAContractEntryWithoutOrchestration()
    {
        var year = FiscalYear.Create("سال", new DateOnly(2026, 3, 21));
        var request = new AutoPostingRequest(year.StartDate, "رویداد خزانه", new[]
        {
            new AutoPostingLine(LedgerAccountId.New(), 100m, 0m),
            new AutoPostingLine(LedgerAccountId.New(), 0m, 100m)
        });

        var entry = new AutoPostingMapper().Build(request, year);
        entry.Post(year);

        Assert.Equal(JournalEntryStatus.Posted, entry.Status);
        Assert.Throws<AccountingDomainException>(() => new AutoPostingMapper().Build(
            request with { Lines = new[] { new AutoPostingLine(LedgerAccountId.New(), 0m, 0m) } }, year));
    }

    private static JournalEntry CreatePosted(FiscalYear year, LedgerAccountId debit, LedgerAccountId credit, decimal amount)
    {
        var entry = JournalEntry.Create(year, year.StartDate, "گزارش");
        entry.AddLine(JournalLine.Debit(1, debit, amount));
        entry.AddLine(JournalLine.Credit(2, credit, amount));
        entry.Post(year);
        return entry;
    }
}
