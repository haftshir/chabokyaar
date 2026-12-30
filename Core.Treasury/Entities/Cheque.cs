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
    public string SayadId { get; }
    public string IssuingBank { get; private set; }
    public BankAccountId? SettlementBankAccountId { get; private set; }
    public PartyId? EndorsedToPartyId { get; private set; }
    public ChequeStatus Status { get; private set; }
    public IReadOnlyList<ChequeStatusHistory> History => _history.AsReadOnly();

    private Cheque(ChequeId id, ChequeDirection direction, PartyId partyId, Money amount, DateOnly dueDate,
        ChequeNumber number, string sayadId, string issuingBank, BankAccountId? settlementBankAccountId) : base(id)
    {
        Direction = direction;
        PartyId = partyId;
        Amount = amount;
        DueDate = dueDate;
        Number = number;
        SayadId = sayadId;
        IssuingBank = issuingBank;
        SettlementBankAccountId = settlementBankAccountId;
        Status = direction == ChequeDirection.Received ? ChequeStatus.InCirculation : ChequeStatus.Issued;
    }

    public static Cheque Create(ChequeDirection direction, PartyId partyId, Money amount, DateOnly dueDate,
        string number, string sayadId, string issuingBank, BankAccountId? settlementBankAccountId = null)
    {
        if (partyId.Value == Guid.Empty) throw new TreasuryDomainException("طرف‌حساب چک اجباری است.", "TREASURY_CHEQUE_PARTY_REQUIRED");
        if (amount.Rials <= 0) throw new TreasuryDomainException("مبلغ چک باید مثبت باشد.", "TREASURY_CHEQUE_AMOUNT_INVALID");
        if (dueDate == default) throw new TreasuryDomainException("سررسید چک اجباری است.", "TREASURY_CHEQUE_DUE_DATE_REQUIRED");
        if (string.IsNullOrWhiteSpace(sayadId)) throw new TreasuryDomainException("شناسه صیاد اجباری است.", "TREASURY_CHEQUE_SAYAD_REQUIRED");
        if (string.IsNullOrWhiteSpace(issuingBank)) throw new TreasuryDomainException("بانک صادرکننده چک اجباری است.", "TREASURY_CHEQUE_BANK_REQUIRED");
        if (settlementBankAccountId is { } accountId && accountId.Value == Guid.Empty) throw new TreasuryDomainException("حساب خزانهٔ تسویه چک نامعتبر است.", "TREASURY_CHEQUE_SETTLEMENT_REQUIRED");
        if (direction == ChequeDirection.Payable && settlementBankAccountId is null) throw new TreasuryDomainException("حساب خزانهٔ چک پرداختی اجباری است.", "TREASURY_CHEQUE_SETTLEMENT_REQUIRED");
        return new Cheque(ChequeId.New(), direction, partyId, amount, dueDate, ChequeNumber.Create(number), sayadId.Trim(), issuingBank.Trim(), settlementBankAccountId);
    }

    public void Deposit(string reason, string user, DateTimeOffset occurredOnUtc, LedgerAccountId? journalEntryId = null)
    {
        EnsureDirection(ChequeDirection.Received);
        Transition(ChequeStatus.InCirculation, ChequeStatus.Deposited, reason, user, occurredOnUtc, journalEntryId);
    }

    public void Deposit(BankAccountId settlementBankAccountId, string reason, string user, DateTimeOffset occurredOnUtc, LedgerAccountId? journalEntryId = null)
    {
        EnsureDirection(ChequeDirection.Received);
        if (settlementBankAccountId.Value == Guid.Empty) throw new TreasuryDomainException("حساب خزانهٔ تسویه چک نامعتبر است.", "TREASURY_CHEQUE_SETTLEMENT_REQUIRED");
        ValidateTransition(ChequeStatus.InCirculation, reason, user);
        Transition(ChequeStatus.InCirculation, ChequeStatus.Deposited, reason, user, occurredOnUtc, journalEntryId);
        SettlementBankAccountId = settlementBankAccountId;
    }

    public void Endorse(PartyId recipient, string reason, string user, DateTimeOffset occurredOnUtc, LedgerAccountId? journalEntryId = null)
    {
        EnsureDirection(ChequeDirection.Received);
        if (recipient.Value == Guid.Empty) throw new TreasuryDomainException("طرف‌حساب دریافت‌کننده چک اجباری است.", "TREASURY_CHEQUE_RECIPIENT_REQUIRED");
        Transition(ChequeStatus.InCirculation, ChequeStatus.Endorsed, reason, user, occurredOnUtc, journalEntryId, recipient);
        EndorsedToPartyId = recipient;
    }

    public void ClearEndorsed(string reason, string user, DateTimeOffset occurredOnUtc, LedgerAccountId? journalEntryId = null)
    {
        EnsureDirection(ChequeDirection.Received);
        Transition(ChequeStatus.Endorsed, ChequeStatus.Cleared, reason, user, occurredOnUtc, journalEntryId, EndorsedToPartyId);
    }

    public void Clear(BankAccount settlementBankAccount, string reason, string user, DateTimeOffset occurredOnUtc, LedgerAccountId? journalEntryId = null)
    {
        if (SettlementBankAccountId is { } selectedAccount && settlementBankAccount.Id != selectedAccount)
            throw new TreasuryDomainException("حساب تسویه چک با حساب بانکی انتخاب‌شده یکسان نیست.", "TREASURY_CHEQUE_SETTLEMENT_MISMATCH");
        var from = Status;
        var allowed = Direction == ChequeDirection.Payable
            ? from == ChequeStatus.Issued
            : from is ChequeStatus.InCirculation or ChequeStatus.Deposited;
        if (!allowed)
            throw new TreasuryDomainException("وضعیت فعلی چک امکان وصول ندارد.", "TREASURY_CHEQUE_INVALID_TRANSITION");

        ValidateTransition(from, reason, user);
        if (Direction == ChequeDirection.Payable)
            settlementBankAccount.DebitForOutgoingCheque(Amount);
        else
            settlementBankAccount.Credit(Amount);
        SettlementBankAccountId = settlementBankAccount.Id;
        Transition(from, ChequeStatus.Cleared, reason, user, occurredOnUtc, journalEntryId);
    }

    public void Bounce(string reason, string user, DateTimeOffset occurredOnUtc, LedgerAccountId? journalEntryId = null)
    {
        if (Status is ChequeStatus.Cleared or ChequeStatus.Cancelled or ChequeStatus.Returned or ChequeStatus.Bounced)
            throw new TreasuryDomainException("وضعیت فعلی چک امکان برگشت ندارد.", "TREASURY_CHEQUE_INVALID_TRANSITION");
        Transition(Status, ChequeStatus.Bounced, reason, user, occurredOnUtc, journalEntryId, EndorsedToPartyId);
    }

    public void MarkAsBounced(string reason, string user, DateTimeOffset occurredOnUtc, LedgerAccountId? journalEntryId = null) =>
        Bounce(reason, user, occurredOnUtc, journalEntryId);

    public void ReturnToCirculation(string reason, string user, DateTimeOffset occurredOnUtc, LedgerAccountId? journalEntryId = null)
    {
        var next = Direction == ChequeDirection.Received ? ChequeStatus.InCirculation : ChequeStatus.Issued;
        Transition(ChequeStatus.Bounced, next, reason, user, occurredOnUtc, journalEntryId);
        EndorsedToPartyId = null;
        if (Direction == ChequeDirection.Received) SettlementBankAccountId = null;
    }

    public void Return(string reason, string user, DateTimeOffset occurredOnUtc, LedgerAccountId? journalEntryId = null) =>
        CancelOrReturn(true, reason, user, occurredOnUtc, journalEntryId);

    public void Cancel(string reason, string user, DateTimeOffset occurredOnUtc, LedgerAccountId? journalEntryId = null) =>
        CancelOrReturn(false, reason, user, occurredOnUtc, journalEntryId);

    public void MarkAsCleared(BankAccount settlementBankAccount, string reason, string user, DateTimeOffset occurredOnUtc, LedgerAccountId? journalEntryId = null) =>
        Clear(settlementBankAccount, reason, user, occurredOnUtc, journalEntryId);

    public void CancelOrReturn(bool returned, string reason, string user, DateTimeOffset occurredOnUtc, LedgerAccountId? journalEntryId = null)
    {
        if (Status is ChequeStatus.Cleared or ChequeStatus.Cancelled or ChequeStatus.Returned)
            throw new TreasuryDomainException("وضعیت فعلی چک امکان ابطال یا عودت ندارد.", "TREASURY_CHEQUE_INVALID_TRANSITION");
        Transition(Status, returned ? ChequeStatus.Returned : ChequeStatus.Cancelled, reason, user, occurredOnUtc, journalEntryId);
    }

    private void EnsureDirection(ChequeDirection direction)
    {
        if (Direction != direction) throw new TreasuryDomainException("عملیات با جهت چک سازگار نیست.", "TREASURY_CHEQUE_DIRECTION_INVALID");
    }

    private void Transition(ChequeStatus expected, ChequeStatus next, string reason, string user, DateTimeOffset occurredOnUtc, LedgerAccountId? journalEntryId, PartyId? endorsedToPartyId = null)
    {
        ValidateTransition(expected, reason, user);
        _history.Add(new ChequeStatusHistory(Status, next, reason.Trim(), user.Trim(), occurredOnUtc, journalEntryId, endorsedToPartyId));
        Status = next;
    }

    private void ValidateTransition(ChequeStatus expected, string reason, string user)
    {
        if (Status != expected) throw new TreasuryDomainException("گذار وضعیت چک مجاز نیست.", "TREASURY_CHEQUE_INVALID_TRANSITION");
        if (string.IsNullOrWhiteSpace(reason)) throw new TreasuryDomainException("علت تغییر وضعیت چک اجباری است.", "TREASURY_CHEQUE_REASON_REQUIRED");
        if (string.IsNullOrWhiteSpace(user)) throw new TreasuryDomainException("کاربر تغییر وضعیت چک اجباری است.", "TREASURY_CHEQUE_USER_REQUIRED");
    }
}
