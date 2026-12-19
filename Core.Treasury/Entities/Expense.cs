using Core.SharedKernel;
using Core.SharedKernel.Ids;
using Core.Treasury.Enums;
using Core.Treasury.Exceptions;

namespace Core.Treasury.Entities;

public sealed class Expense
{
    public Guid Id { get; }
    public PartyId PartyId { get; }
    public Money Amount { get; }
    public Guid? ReferenceDocumentId { get; }
    public ExpenseSettlementStatus Status { get; private set; }
    public Money SettledAmount { get; private set; }
    public Money OutstandingAmount => Amount - SettledAmount;

    private Expense(PartyId partyId, Money amount, ExpenseSettlementStatus status, Guid? referenceDocumentId)
    {
        if (partyId.Value == Guid.Empty) throw new TreasuryDomainException("طرف‌حساب هزینه اجباری است.", "TREASURY_EXPENSE_PARTY_REQUIRED");
        if (amount.Rials <= 0) throw new TreasuryDomainException("مبلغ هزینه باید مثبت باشد.", "TREASURY_EXPENSE_AMOUNT_INVALID");
        Id = Guid.NewGuid();
        PartyId = partyId;
        Amount = amount;
        Status = status;
        SettledAmount = status == ExpenseSettlementStatus.Settled ? amount : Money.Zero;
        ReferenceDocumentId = referenceDocumentId;
    }

    public static Expense RecordPaid(Money amount, PartyId partyId, Guid? referenceDocumentId = null) =>
        new(partyId, amount, ExpenseSettlementStatus.Settled, referenceDocumentId);

    public static Expense RecordCredit(Money amount, PartyId partyId, Guid? referenceDocumentId = null) =>
        new(partyId, amount, ExpenseSettlementStatus.Credit, referenceDocumentId);

    public void Settle(Money amount)
    {
        if (Status != ExpenseSettlementStatus.Credit) throw new TreasuryDomainException("این هزینه قبلاً تسویه شده است.", "TREASURY_EXPENSE_ALREADY_SETTLED");
        if (amount.Rials <= 0 || amount.Rials != OutstandingAmount.Rials) throw new TreasuryDomainException("مبلغ تسویه باید برابر بدهی هزینه باشد.", "TREASURY_EXPENSE_SETTLEMENT_AMOUNT_INVALID");
        SettledAmount += amount;
        Status = ExpenseSettlementStatus.Settled;
    }
}
