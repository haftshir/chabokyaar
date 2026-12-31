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
    public bool IsDeleted { get; private set; }
    private bool _openingBalanceRegistered;

    private CashBox(CashBoxId id, string title, Money openingBalance, LedgerAccountId ledgerAccountId, bool isDefault)
        : base(id)
    {
        Title = title;
        Balance = openingBalance;
        LedgerAccountId = ledgerAccountId;
        IsDefault = isDefault;
        IsActive = true;
        _openingBalanceRegistered = openingBalance.Rials != 0;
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
    public void RegisterOpeningBalance(Guid referenceId, Money amount)
    {
        if (referenceId == Guid.Empty) throw new TreasuryDomainException("مرجع افتتاحیه اجباری است.", "TREASURY_OPENING_REFERENCE_REQUIRED");
        if (_openingBalanceRegistered) throw new TreasuryDomainException("موجودی افتتاحیه قبلاً ثبت شده است.", "TREASURY_OPENING_BALANCE_DUPLICATE");
        if (amount.Rials < 0) throw new TreasuryDomainException("موجودی افتتاحیه نمی‌تواند منفی باشد.", "TREASURY_CASHBOX_OPENING_NEGATIVE");
        Balance = amount;
        _openingBalanceRegistered = true;
    }

    public void Receive(Money amount, PartyId partyId, Guid? referenceDocumentId = null)
    {
        EnsureActive();
        EnsureParty(partyId);
        EnsurePositive(amount);
        Balance += amount;
        HasOperationalHistory = true;
    }

    public void Pay(Money amount, PartyId partyId, Guid? referenceDocumentId = null)
    {
        EnsureActive();
        EnsureParty(partyId);
        EnsurePositive(amount);
        if (Balance.Rials < amount.Rials) throw new TreasuryDomainException("موجودی صندوق کافی نیست.", "TREASURY_CASHBOX_INSUFFICIENT_FUNDS");
        Balance -= amount;
        HasOperationalHistory = true;
    }

    internal void WithdrawForOwner(Money amount)
    {
        EnsureActive();
        EnsurePositive(amount);
        if (Balance.Rials < amount.Rials) throw new TreasuryDomainException("موجودی صندوق کافی نیست.", "TREASURY_CASHBOX_INSUFFICIENT_FUNDS");
        Balance -= amount;
        HasOperationalHistory = true;
    }

    internal void ReceiveFromOwner(Money amount)
    {
        EnsureActive();
        EnsurePositive(amount);
        Balance += amount;
        HasOperationalHistory = true;
    }

    public Expense RecordPaidExpense(Money amount, string label, bool isWage = false, PartyId? partyId = null, Guid? referenceDocumentId = null)
    {
        var expense = Expense.RecordPaid(amount, label, isWage, partyId, Id.Value, referenceDocumentId);
        EnsureActive();
        if (Balance.Rials < amount.Rials) throw new TreasuryDomainException("موجودی صندوق کافی نیست.", "TREASURY_CASHBOX_INSUFFICIENT_FUNDS");
        Balance -= amount;
        HasOperationalHistory = true;
        return expense;
    }

    public void TransferOut(Money amount, CashBoxId targetId)
        => TransferOut(amount, targetId.Value);

    public void TransferOut(Money amount, Guid targetId)
    {
        EnsureActive();
        EnsurePositive(amount);
        if (targetId == Guid.Empty || targetId == Id.Value) throw new TreasuryDomainException("مقصد انتقال نامعتبر است.", "TREASURY_TRANSFER_TARGET_INVALID");
        if (Balance.Rials < amount.Rials) throw new TreasuryDomainException("موجودی صندوق کافی نیست.", "TREASURY_CASHBOX_INSUFFICIENT_FUNDS");
        Balance -= amount;
        HasOperationalHistory = true;
    }

    public void TransferIn(Money amount, CashBoxId sourceId)
        => TransferIn(amount, sourceId.Value);

    public void TransferIn(Money amount, Guid sourceId)
    {
        EnsureActive();
        EnsurePositive(amount);
        if (sourceId == Guid.Empty || sourceId == Id.Value) throw new TreasuryDomainException("مبدأ انتقال نامعتبر است.", "TREASURY_TRANSFER_SOURCE_INVALID");
        Balance += amount;
        HasOperationalHistory = true;
    }

    public void Delete()
    {
        if (HasOperationalHistory) throw new TreasuryDomainException("منبع دارای گردش قابل حذف نیست و فقط می‌تواند غیرفعال شود.", "TREASURY_RESOURCE_HAS_OPERATIONAL_HISTORY");
        IsDeleted = true;
        IsActive = false;
    }

    public void MarkOperationalHistory() => HasOperationalHistory = true;

    private void EnsureActive()
    {
        if (!IsActive || IsDeleted) throw new TreasuryDomainException("صندوق غیرفعال است.", "TREASURY_CASHBOX_INACTIVE");
    }

    private static void EnsureParty(PartyId partyId)
    {
        if (partyId.Value == Guid.Empty) throw new TreasuryDomainException("طرف‌حساب عملیات اجباری است.", "TREASURY_OPERATION_PARTY_REQUIRED");
    }

    private static void EnsurePositive(Money amount)
    {
        if (amount.Rials <= 0) throw new TreasuryDomainException("مبلغ عملیات باید مثبت باشد.", "TREASURY_OPERATION_AMOUNT_INVALID");
    }
}
