using Core.Accounting.Exceptions;
using Core.SharedKernel.Ids;

namespace Core.Accounting.Entities;

public sealed class ExpenseCategory
{
    private ExpenseCategory(Guid id, string code, string title, LedgerAccountId expenseAccountId, bool isSystem)
    {
        Id = id;
        Code = code;
        Title = title;
        ExpenseAccountId = expenseAccountId;
        IsSystem = isSystem;
        IsActive = true;
    }

    public Guid Id { get; }
    public string Code { get; }
    public string Title { get; }
    public LedgerAccountId ExpenseAccountId { get; }
    public bool IsSystem { get; }
    public bool IsActive { get; private set; }

    internal static ExpenseCategory Create(string code, string title, LedgerAccountId accountId, bool isSystem)
    {
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(title) || accountId == default)
            throw new AccountingDomainException("کد، عنوان و حساب هزینه الزامی است.");
        return new ExpenseCategory(Guid.NewGuid(), code.Trim(), title.Trim(), accountId, isSystem);
    }

    public void Deactivate()
    {
        if (IsSystem)
            throw new AccountingDomainException("دستهٔ هزینهٔ سیستمی قابل حذف یا غیرفعال‌سازی نیست.");
        IsActive = false;
    }
}
