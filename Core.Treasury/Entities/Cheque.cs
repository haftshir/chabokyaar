using Core.SharedKernel;
using Core.SharedKernel.Ids;
using Core.Treasury.Enums;
using Core.Treasury.Exceptions;
using Core.Treasury.ValueObjects;

namespace Core.Treasury.Entities;

public sealed class Cheque : AggregateRoot<ChequeId>
{
    private readonly List<ChequeStatusHistory> _history = [];

    public ChequeDirection Direction { get; private set; }
    public PartyId PartyId { get; private set; }
    public Money Amount { get; private set; }
    public DateOnly DueDate { get; private set; }
    public ChequeNumber Number { get; private set; }
    public string IssuingBank { get; private set; }
    public BankAccountId SettlementBankAccountId { get; private set; }
    public ChequeStatus Status { get; private set; }
    public IReadOnlyList<ChequeStatusHistory> History => _history.AsReadOnly();

    private Cheque(ChequeId id, ChequeDirection direction, PartyId partyId, Money amount, DateOnly dueDate,
        ChequeNumber number, string issuingBank, BankAccountId settlementBankAccountId) : base(id)
    {
        Direction = direction;
        PartyId = partyId;
        Amount = amount;
        DueDate = dueDate;
        Number = number;
        IssuingBank = issuingBank;
        SettlementBankAccountId = settlementBankAccountId;
        Status = direction == ChequeDirection.Received ? ChequeStatus.InCirculation : ChequeStatus.Issued;
    }

    public static Cheque Create(ChequeDirection direction, PartyId partyId, Money amount, DateOnly dueDate,
        string number, string issuingBank, BankAccountId settlementBankAccountId)
    {
        if (partyId.Value == Guid.Empty) throw new TreasuryDomainException("طرف‌حساب چک اجباری است.", "TREASURY_CHEQUE_PARTY_REQUIRED");
        if (amount.Rials <= 0) throw new TreasuryDomainException("مبلغ چک باید مثبت باشد.", "TREASURY_CHEQUE_AMOUNT_INVALID");
        if (dueDate == default) throw new TreasuryDomainException("سررسید چک اجباری است.", "TREASURY_CHEQUE_DUE_DATE_REQUIRED");
        if (string.IsNullOrWhiteSpace(issuingBank)) throw new TreasuryDomainException("بانک صادرکننده چک اجباری است.", "TREASURY_CHEQUE_BANK_REQUIRED");
        if (settlementBankAccountId.Value == Guid.Empty) throw new TreasuryDomainException("حساب خزانهٔ تسویه چک اجباری است.", "TREASURY_CHEQUE_SETTLEMENT_REQUIRED");
        return new Cheque(ChequeId.New(), direction, partyId, amount, dueDate, ChequeNumber.Create(number), issuingBank.Trim(), settlementBankAccountId);
    }

    public void Deposit(string reason, string user, DateTimeOffset occurredOnUtc, LedgerAccountId? journalEntryId = null)
    {
        EnsureDirection(ChequeDirection.Received);
        Transition(ChequeStatus.InCirculation, ChequeStatus.Deposited, reason, user, occurredOnUtc, journalEntryId);
    }

    public void Endorse(string reason, string user, DateTimeOffset occurredOnUtc, LedgerAccountId? journalEntryId = null)
    {
        EnsureDirection(ChequeDirection.Received);
        Transition(ChequeStatus.InCirculation, ChequeStatus.Endorsed, reason, user, occurredOnUtc, journalEntryId);
    }

    public void Clear(BankAccount settlementBankAccount, string reason, string user, DateTimeOffset occurredOnUtc, LedgerAccountId? journalEntryId = null)
    {
        if (settlementBankAccount.Id != SettlementBankAccountId)
            throw new TreasuryDomainException("حساب تسویه چک با حساب بانکی انتخاب‌شده یکسان نیست.", "TREASURY_CHEQUE_SETTLEMENT_MISMATCH");
        var from = Status;
        var allowed = Direction == ChequeDirection.Payable ? ChequeStatus.Issued : ChequeStatus.Deposited;
        if (from != allowed)
            throw new TreasuryDomainException("وضعیت فعلی چک امکان وصول ندارد.", "TREASURY_CHEQUE_INVALID_TRANSITION");

        if (Direction == ChequeDirection.Payable)
            settlementBankAccount.DebitForOutgoingCheque(Amount);
        else
            settlementBankAccount.Credit(Amount);
        Transition(from, ChequeStatus.Cleared, reason, user, occurredOnUtc, journalEntryId);
    }

    public void Bounce(string reason, string user, DateTimeOffset occurredOnUtc, LedgerAccountId? journalEntryId = null)
    {
        if (Status is ChequeStatus.Cleared or ChequeStatus.Cancelled or ChequeStatus.Returned or ChequeStatus.Bounced)
            throw new TreasuryDomainException("وضعیت فعلی چک امکان برگشت ندارد.", "TREASURY_CHEQUE_INVALID_TRANSITION");
        Transition(Status, ChequeStatus.Bounced, reason, user, occurredOnUtc, journalEntryId);
    }

    public void MarkAsBounced(string reason, string user, DateTimeOffset occurredOnUtc, LedgerAccountId? journalEntryId = null) =>
        Bounce(reason, user, occurredOnUtc, journalEntryId);

    public void Return(string reason, string user, DateTimeOffset occurredOnUtc, LedgerAccountId? journalEntryId = null) =>
        CancelOrReturn(true, reason, user, occurredOnUtc, journalEntryId);

    public void Cancel(string reason, string user, DateTimeOffset occurredOnUtc, LedgerAccountId? journalEntryId = null) =>
        CancelOrReturn(false, reason, user, occurredOnUtc, journalEntryId);

    public void MarkAsCleared(BankAccount settlementBankAccount, string reason, string user, DateTimeOffset occurredOnUtc, LedgerAccountId? journalEntryId = null) =>
        Clear(settlementBankAccount, reason, user, occurredOnUtc, journalEntryId);

    public void CancelOrReturn(bool returned, string reason, string user, DateTimeOffset occurredOnUtc, LedgerAccountId? journalEntryId = null)
    {
        EnsureDirection(ChequeDirection.Payable);
        Transition(ChequeStatus.Issued, returned ? ChequeStatus.Returned : ChequeStatus.Cancelled, reason, user, occurredOnUtc, journalEntryId);
    }

    private void EnsureDirection(ChequeDirection direction)
    {
        if (Direction != direction) throw new TreasuryDomainException("عملیات با جهت چک سازگار نیست.", "TREASURY_CHEQUE_DIRECTION_INVALID");
    }

    private void Transition(ChequeStatus expected, ChequeStatus next, string reason, string user, DateTimeOffset occurredOnUtc, LedgerAccountId? journalEntryId)
    {
        if (Status != expected) throw new TreasuryDomainException("گذار وضعیت چک مجاز نیست.", "TREASURY_CHEQUE_INVALID_TRANSITION");
        if (string.IsNullOrWhiteSpace(reason)) throw new TreasuryDomainException("علت تغییر وضعیت چک اجباری است.", "TREASURY_CHEQUE_REASON_REQUIRED");
        if (string.IsNullOrWhiteSpace(user)) throw new TreasuryDomainException("کاربر تغییر وضعیت چک اجباری است.", "TREASURY_CHEQUE_USER_REQUIRED");
        _history.Add(new ChequeStatusHistory(Status, next, reason.Trim(), user.Trim(), occurredOnUtc, journalEntryId));
        Status = next;
    }
}
