using Core.SharedKernel;
using Core.SharedKernel.Ids;
using Core.Treasury.Exceptions;

namespace Core.Treasury.Entities;

public sealed class PosTerminal : AggregateRoot<PosTerminalId>
{
    public string Title { get; private set; }
    public string TerminalNumber { get; private set; }
    public BankAccountId BankAccountId { get; private set; }
    public bool IsActive { get; private set; }
    public bool IsDefault { get; private set; }

    private PosTerminal(PosTerminalId id, string title, string terminalNumber, BankAccountId bankAccountId, bool isDefault) : base(id)
    {
        Title = title; TerminalNumber = terminalNumber; BankAccountId = bankAccountId; IsDefault = isDefault; IsActive = true;
    }

    public static PosTerminal Create(string title, string terminalNumber, BankAccountId bankAccountId, bool isDefault = false)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new TreasuryDomainException("عنوان کارتخوان اجباری است.", "TREASURY_POS_TITLE_REQUIRED");
        if (string.IsNullOrWhiteSpace(terminalNumber)) throw new TreasuryDomainException("شماره پایانه اجباری است.", "TREASURY_POS_NUMBER_REQUIRED");
        if (bankAccountId.Value == Guid.Empty) throw new TreasuryDomainException("اتصال کارتخوان به حساب بانکی اجباری است.", "TREASURY_POS_BANK_REQUIRED");
        return new PosTerminal(PosTerminalId.New(), title.Trim(), terminalNumber.Trim(), bankAccountId, isDefault);
    }

    public void Deactivate() => IsActive = false;
    public void Activate() => IsActive = true;
    public void ChangeBankAccount(BankAccountId bankAccountId)
    {
        if (bankAccountId.Value == Guid.Empty) throw new TreasuryDomainException("اتصال کارتخوان به حساب بانکی اجباری است.", "TREASURY_POS_BANK_REQUIRED");
        BankAccountId = bankAccountId;
    }
    public void SetDefault(bool value = true) => IsDefault = value;
}
