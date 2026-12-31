using Core.SharedKernel;
using Core.SharedKernel.Ids;
using Core.Treasury.Exceptions;
using Core.Treasury.ValueObjects;

namespace Core.Treasury.Entities;

public sealed class BankAccount : AggregateRoot<BankAccountId>
{
    public string BankName { get; private set; }
    public string Title { get; private set; }
    public BankCardNumber CardNumber { get; private set; }
    public BankAccountNumber? AccountNumber { get; private set; }
    public Iban? Iban { get; private set; }
    public bool IsActive { get; private set; }
    public LedgerAccountId LedgerAccountId { get; private set; }
    public Money Balance { get; private set; }
    public bool HasOperationalHistory { get; private set; }
    public bool IsDeleted { get; private set; }
    private bool _openingBalanceRegistered;
    private Guid? _openingBalanceReference;

    private BankAccount(BankAccountId id, string bankName, string title, BankCardNumber cardNumber,
        BankAccountNumber? accountNumber, Iban? iban, Money openingBalance, LedgerAccountId ledgerAccountId)
        : base(id)
    {
        BankName = bankName;
        Title = title;
        CardNumber = cardNumber;
        AccountNumber = accountNumber;
        Iban = iban;
        Balance = openingBalance;
        LedgerAccountId = ledgerAccountId;
        IsActive = true;
        _openingBalanceRegistered = openingBalance.Rials != 0;
    }

    public static BankAccount Create(string bankName, string title, string cardNumber,
        LedgerAccountId ledgerAccountId, Money openingBalance = default, string? accountNumber = null, string? iban = null)
    {
        if (string.IsNullOrWhiteSpace(bankName))
            throw new TreasuryDomainException("نام بانک اجباری است.", "TREASURY_BANK_NAME_REQUIRED");
        if (string.IsNullOrWhiteSpace(title))
            throw new TreasuryDomainException("عنوان حساب بانکی اجباری است.", "TREASURY_BANK_TITLE_REQUIRED");
        if (openingBalance.Rials < 0)
            throw new TreasuryDomainException("موجودی اولیه حساب بانکی نمی‌تواند منفی باشد.", "TREASURY_BANK_OPENING_NEGATIVE");
        return new BankAccount(BankAccountId.New(), bankName.Trim(), title.Trim(), BankCardNumber.Create(cardNumber),
            accountNumber is null ? null : BankAccountNumber.Create(accountNumber),
            iban is null ? null : Iban.Create(iban), openingBalance, ledgerAccountId);
    }

    public void RegisterOpeningBalance(Guid referenceId, Money amount)
    {
        if (referenceId == Guid.Empty)
            throw new TreasuryDomainException("مرجع افتتاحیه اجباری است.", "TREASURY_OPENING_REFERENCE_REQUIRED");
        if (_openingBalanceRegistered || _openingBalanceReference is not null)
            throw new TreasuryDomainException("موجودی افتتاحیه قبلاً ثبت شده است.", "TREASURY_OPENING_BALANCE_DUPLICATE");
        if (amount.Rials < 0)
            throw new TreasuryDomainException("موجودی افتتاحیه نمی‌تواند منفی باشد.", "TREASURY_OPENING_NEGATIVE");
        _openingBalanceReference = referenceId;
        _openingBalanceRegistered = true;
        Balance = amount;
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
        DebitForOutgoingCheque(amount);
    }

    internal void WithdrawForOwner(Money amount)
    {
        EnsureActive();
        EnsurePositive(amount);
        if (Balance.Rials < amount.Rials) throw new TreasuryDomainException("موجودی حساب بانکی کافی نیست.", "TREASURY_BANK_INSUFFICIENT_FUNDS");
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
        DebitForOutgoingCheque(amount);
        return expense;
    }

    public void TransferOut(Money amount, BankAccountId targetId)
        => TransferOut(amount, targetId.Value);

    public void TransferOut(Money amount, Guid targetId)
    {
        EnsureActive();
        EnsurePositive(amount);
        if (targetId == Guid.Empty || targetId == Id.Value) throw new TreasuryDomainException("مقصد انتقال نامعتبر است.", "TREASURY_TRANSFER_TARGET_INVALID");
        DebitForOutgoingCheque(amount);
    }

    public void TransferIn(Money amount, BankAccountId sourceId)
        => TransferIn(amount, sourceId.Value);

    public void TransferIn(Money amount, Guid sourceId)
    {
        EnsureActive();
        EnsurePositive(amount);
        if (sourceId == Guid.Empty || sourceId == Id.Value) throw new TreasuryDomainException("مبدأ انتقال نامعتبر است.", "TREASURY_TRANSFER_SOURCE_INVALID");
        Balance += amount;
        HasOperationalHistory = true;
    }

    public void DebitForOutgoingCheque(Money amount)
    {
        if (!IsActive)
            throw new TreasuryDomainException("حساب بانکی غیرفعال است.", "TREASURY_BANK_INACTIVE");
        if (amount.Rials <= 0 || Balance.Rials < amount.Rials)
            throw new TreasuryDomainException("موجودی حساب بانکی برای پاس‌کردن چک کافی نیست.", "TREASURY_BANK_INSUFFICIENT_FUNDS");
        Balance -= amount;
        HasOperationalHistory = true;
    }

    public void Credit(Money amount)
    {
        EnsureActive();
        if (amount.Rials <= 0) throw new TreasuryDomainException("مبلغ واریز باید مثبت باشد.", "TREASURY_CREDIT_AMOUNT_INVALID");
        Balance += amount;
        HasOperationalHistory = true;
    }

    public void Deactivate() => IsActive = false;
    public void Activate() => IsActive = true;
    public void MarkOperationalHistory() => HasOperationalHistory = true;

    public void Delete()
    {
        if (HasOperationalHistory) throw new TreasuryDomainException("منبع دارای گردش قابل حذف نیست و فقط می‌تواند غیرفعال شود.", "TREASURY_RESOURCE_HAS_OPERATIONAL_HISTORY");
        IsDeleted = true;
        IsActive = false;
    }

    private void EnsureActive()
    {
        if (!IsActive || IsDeleted) throw new TreasuryDomainException("حساب بانکی غیرفعال است.", "TREASURY_BANK_INACTIVE");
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
