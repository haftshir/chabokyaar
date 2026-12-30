using Core.SharedKernel;
using Core.SharedKernel.Ids;
using Core.Treasury.Enums;
using Core.Treasury.Exceptions;

namespace Core.Treasury.Entities;

public sealed class Expense
{
    public Guid Id { get; }
    public PartyId? PartyId { get; }
    public string Label { get; }
    public bool IsWage { get; }
    public Guid SourceResourceId { get; }
    public Money Amount { get; }
    public Guid? ReferenceDocumentId { get; }
    public ExpenseSettlementStatus Status { get; private set; }
    public Money SettledAmount { get; private set; }
    public Money OutstandingAmount => Amount - SettledAmount;

    private Expense(PartyId? partyId, Money amount, string label, bool isWage, Guid sourceResourceId, Guid? referenceDocumentId)
    {
        if (isWage && (partyId is null || partyId.Value.Value == Guid.Empty)) throw new TreasuryDomainException("طرف‌حساب دستمزد اجباری است.", "TREASURY_EXPENSE_PARTY_REQUIRED");
        if (partyId is not null && partyId.Value.Value == Guid.Empty) throw new TreasuryDomainException("طرف‌حساب هزینه نامعتبر است.", "TREASURY_EXPENSE_PARTY_REQUIRED");
        if (string.IsNullOrWhiteSpace(label)) throw new TreasuryDomainException("برچسب هزینه اجباری است.", "TREASURY_EXPENSE_LABEL_REQUIRED");
        if (amount.Rials <= 0) throw new TreasuryDomainException("مبلغ هزینه باید مثبت باشد.", "TREASURY_EXPENSE_AMOUNT_INVALID");
        if (sourceResourceId == Guid.Empty) throw new TreasuryDomainException("منبع پرداخت هزینه اجباری است.", "TREASURY_EXPENSE_SOURCE_REQUIRED");
        Id = Guid.NewGuid();
        PartyId = partyId;
        Amount = amount;
        Label = label.Trim();
        IsWage = isWage;
        SourceResourceId = sourceResourceId;
        Status = ExpenseSettlementStatus.Settled;
        SettledAmount = amount;
        ReferenceDocumentId = referenceDocumentId;
    }

    internal static Expense RecordPaid(Money amount, string label, bool isWage, PartyId? partyId, Guid sourceResourceId, Guid? referenceDocumentId) =>
        new(partyId, amount, label, isWage, sourceResourceId, referenceDocumentId);
}
