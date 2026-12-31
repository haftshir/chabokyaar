using Core.Accounting.Entities;
using Core.Accounting.Enums;
using Core.Accounting.Exceptions;

namespace Core.Accounting.Services;

public sealed class AccountingDefaults
{
    private readonly Dictionary<SystemAccountKind, Account> _accounts;
    private readonly List<ExpenseCategory> _expenseCategories;
    private readonly List<Account> _allAccounts;

    private AccountingDefaults(Dictionary<SystemAccountKind, Account> accounts, IReadOnlyList<ExpenseCategory> expenseCategories)
    {
        _accounts = accounts;
        _expenseCategories = expenseCategories.ToList();
        _allAccounts = accounts.Values.ToList();
    }

    public IReadOnlyDictionary<SystemAccountKind, Account> Accounts => _accounts;
    public IReadOnlyList<Account> AllAccounts => _allAccounts.AsReadOnly();
    public IReadOnlyList<ExpenseCategory> ExpenseCategories => _expenseCategories.AsReadOnly();

    public static AccountingDefaults Create()
    {
        var accounts = new Dictionary<SystemAccountKind, Account>
        {
            [SystemAccountKind.Cash] = Account.CreateSystem("1101", "صندوق", AccountType.Asset, AccountNature.Debit),
            [SystemAccountKind.Bank] = Account.CreateSystem("1102", "بانک", AccountType.Asset, AccountNature.Debit),
            [SystemAccountKind.AccountsReceivable] = Account.CreateSystem("1201", "حساب‌های دریافتنی", AccountType.Asset, AccountNature.Debit),
            [SystemAccountKind.Inventory] = Account.CreateSystem("1301", "موجودی کالا", AccountType.Asset, AccountNature.Debit),
            [SystemAccountKind.AccountsPayable] = Account.CreateSystem("2101", "حساب‌های پرداختنی", AccountType.Liability, AccountNature.Credit),
            [SystemAccountKind.Capital] = Account.CreateSystem("3101", "سرمایه", AccountType.Equity, AccountNature.Credit),
            [SystemAccountKind.OwnerContribution] = Account.CreateSystem("3102", "آورده مالک", AccountType.Equity, AccountNature.Credit),
            [SystemAccountKind.OwnerWithdrawal] = Account.CreateSystem("3103", "برداشت مالک", AccountType.Equity, AccountNature.Debit),
            [SystemAccountKind.SalesRevenue] = Account.CreateSystem("4101", "درآمد فروش", AccountType.Revenue, AccountNature.Credit),
            [SystemAccountKind.SalesDiscount] = Account.CreateSystem("4201", "تخفیف فروش", AccountType.ContraRevenue, AccountNature.Debit),
            [SystemAccountKind.SalesReturn] = Account.CreateSystem("4202", "برگشت از فروش", AccountType.ContraRevenue, AccountNature.Debit),
            [SystemAccountKind.CostOfGoodsSold] = Account.CreateSystem("5101", "بهای تمام‌شده", AccountType.CostOfGoodsSold, AccountNature.Debit),
            [SystemAccountKind.OperatingExpense] = Account.CreateSystem("6101", "هزینه‌های عملیاتی", AccountType.Expense, AccountNature.Debit)
        };

        var categories = new List<ExpenseCategory>
        {
            ExpenseCategory.Create("EXP-GENERAL", "هزینه عمومی", accounts[SystemAccountKind.OperatingExpense].Id, true),
            ExpenseCategory.Create("EXP-SELLING", "هزینه فروش", accounts[SystemAccountKind.OperatingExpense].Id, true),
            ExpenseCategory.Create("EXP-ADMIN", "هزینه اداری", accounts[SystemAccountKind.OperatingExpense].Id, true)
        };
        return new AccountingDefaults(accounts, categories);
    }

    public ExpenseCategory AddExpenseCategory(string code, string title)
    {
        EnsureUniqueCode(code);
        var account = Account.CreateExpenseAccount(code.Trim(), title.Trim(), _accounts[SystemAccountKind.OperatingExpense].Id);
        _allAccounts.Add(account);
        var category = ExpenseCategory.Create(code, title, account.Id, false);
        _expenseCategories.Add(category);
        return category;
    }

    public Account AddTreasuryResourceSubAccount(Guid resourceId, string title, SystemAccountKind resourceKind)
    {
        if (resourceId == Guid.Empty)
            throw new AccountingDomainException("شناسه منبع خزانه الزامی است.");
        if (resourceKind is not (SystemAccountKind.Cash or SystemAccountKind.Bank))
            throw new AccountingDomainException("منبع خزانه فقط می‌تواند صندوق یا بانک باشد.");
        var parent = _accounts[resourceKind];
        var existing = _allAccounts.FirstOrDefault(account => account.ExternalResourceId == resourceId);
        if (existing is not null)
            return existing;
        var code = $"{parent.Code}-{resourceId:N}";
        var account = Account.CreateTreasurySubAccount(code, title, parent, resourceId);
        _allAccounts.Add(account);
        return account;
    }

    public bool DeactivateExpenseCategory(Guid categoryId)
    {
        var category = _expenseCategories.FirstOrDefault(item => item.Id == categoryId);
        if (category is null)
            return false;
        category.Deactivate();
        return true;
    }

    private void EnsureUniqueCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code) || _allAccounts.Any(account => account.Code.Equals(code.Trim(), StringComparison.OrdinalIgnoreCase)))
            throw new AccountingDomainException("کد حساب تکراری یا خالی است.");
    }
}
