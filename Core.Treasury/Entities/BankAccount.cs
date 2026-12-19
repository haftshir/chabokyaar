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
        if (_openingBalanceReference is not null)
            throw new TreasuryDomainException("موجودی افتتاحیه قبلاً ثبت شده است.", "TREASURY_OPENING_BALANCE_DUPLICATE");
        if (amount.Rials < 0)
            throw new TreasuryDomainException("موجودی افتتاحیه نمی‌تواند منفی باشد.", "TREASURY_OPENING_NEGATIVE");
        _openingBalanceReference = referenceId;
        Balance = amount;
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
        if (amount.Rials <= 0) throw new TreasuryDomainException("مبلغ واریز باید مثبت باشد.", "TREASURY_CREDIT_AMOUNT_INVALID");
        Balance += amount;
        HasOperationalHistory = true;
    }

    public void Deactivate() => IsActive = false;
    public void Activate() => IsActive = true;
    public void MarkOperationalHistory() => HasOperationalHistory = true;
}
