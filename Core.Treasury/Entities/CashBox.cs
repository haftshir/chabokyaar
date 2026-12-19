using Core.SharedKernel;
using Core.SharedKernel.Ids;
using Core.Treasury.Exceptions;

namespace Core.Treasury.Entities;

public sealed class CashBox : AggregateRoot<CashBoxId>
{
    public string Title { get; private set; }
    public bool IsActive { get; private set; }
    public bool IsDefault { get; private set; }
    public LedgerAccountId LedgerAccountId { get; private set; }
    public Money Balance { get; private set; }
    public bool HasOperationalHistory { get; private set; }

    private CashBox(CashBoxId id, string title, Money openingBalance, LedgerAccountId ledgerAccountId, bool isDefault)
        : base(id)
    {
        Title = title;
        Balance = openingBalance;
        LedgerAccountId = ledgerAccountId;
        IsDefault = isDefault;
        IsActive = true;
    }

    public static CashBox Create(string title, Money openingBalance, LedgerAccountId ledgerAccountId, bool isDefault = false)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new TreasuryDomainException("عنوان صندوق اجباری است.", "TREASURY_CASHBOX_TITLE_REQUIRED");
        if (openingBalance.Rials < 0)
            throw new TreasuryDomainException("موجودی اولیه صندوق نمی‌تواند منفی باشد.", "TREASURY_CASHBOX_OPENING_NEGATIVE");
        return new CashBox(CashBoxId.New(), title.Trim(), openingBalance, ledgerAccountId, isDefault);
    }

    public void Deactivate() => IsActive = false;
    public void Activate() => IsActive = true;
    public void SetDefault(bool value = true) => IsDefault = value;
    public void MarkOperationalHistory() => HasOperationalHistory = true;
}
