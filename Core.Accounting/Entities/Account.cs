using Core.Accounting.Enums;
using Core.Accounting.Exceptions;
using Core.SharedKernel.Ids;

namespace Core.Accounting.Entities;

public sealed class Account
{
    private Account(LedgerAccountId id, string code, string title, AccountType type, AccountNature nature,
        LedgerAccountId? parentAccountId, bool isSystem)
    {
        Id = id;
        Code = code;
        Title = title;
        Type = type;
        Nature = nature;
        ParentAccountId = parentAccountId;
        IsSystem = isSystem;
        IsActive = true;
    }

    public LedgerAccountId Id { get; }
    public string Code { get; }
    public string Title { get; }
    public AccountType Type { get; }
    public AccountNature Nature { get; }
    public LedgerAccountId? ParentAccountId { get; }
    public bool IsSystem { get; }
    public bool IsActive { get; private set; }

    internal static Account CreateSystem(string code, string title, AccountType type, AccountNature nature,
        LedgerAccountId? parentAccountId = null) => Create(code, title, type, nature, parentAccountId, true);

    internal static Account CreateExpenseAccount(string code, string title, LedgerAccountId? parentAccountId = null) =>
        Create(code, title, AccountType.Expense, AccountNature.Debit, parentAccountId, true);

    private static Account Create(string code, string title, AccountType type, AccountNature nature,
        LedgerAccountId? parentAccountId, bool isSystem)
    {
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(title))
            throw new AccountingDomainException("کد و عنوان حساب الزامی است.");

        return new Account(LedgerAccountId.New(), code.Trim(), title.Trim(), type, nature, parentAccountId, isSystem);
    }

    public void Deactivate()
    {
        if (IsSystem)
            throw new AccountingDomainException("حساب سیستمی قابل غیرفعال‌سازی نیست.");
        IsActive = false;
    }
}
