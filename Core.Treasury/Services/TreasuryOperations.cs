using Core.SharedKernel;
using Core.SharedKernel.Ids;
using Core.Treasury.Entities;
using Core.Treasury.Exceptions;

namespace Core.Treasury.Services;

public static class TreasuryOperations
{
    public static TreasuryOperation Receive(CashBox target, Money amount, PartyId partyId, Guid? referenceDocumentId = null, DateTimeOffset? occurredOnUtc = null)
    {
        target.Receive(amount, partyId, referenceDocumentId);
        return TreasuryOperation.Receive(amount, partyId, target.Id.Value, referenceDocumentId, occurredOnUtc);
    }

    public static TreasuryOperation Receive(BankAccount target, Money amount, PartyId partyId, Guid? referenceDocumentId = null, DateTimeOffset? occurredOnUtc = null)
    {
        target.Receive(amount, partyId, referenceDocumentId);
        return TreasuryOperation.Receive(amount, partyId, target.Id.Value, referenceDocumentId, occurredOnUtc);
    }

    public static TreasuryOperation Pay(CashBox source, Money amount, PartyId partyId, Guid? referenceDocumentId = null, DateTimeOffset? occurredOnUtc = null)
    {
        source.Pay(amount, partyId, referenceDocumentId);
        return TreasuryOperation.Pay(amount, partyId, source.Id.Value, referenceDocumentId, occurredOnUtc);
    }

    public static TreasuryOperation Pay(BankAccount source, Money amount, PartyId partyId, Guid? referenceDocumentId = null, DateTimeOffset? occurredOnUtc = null)
    {
        source.Pay(amount, partyId, referenceDocumentId);
        return TreasuryOperation.Pay(amount, partyId, source.Id.Value, referenceDocumentId, occurredOnUtc);
    }

    public static TreasuryOperation Transfer(CashBox source, CashBox target, Money amount, PartyId partyId, DateTimeOffset? occurredOnUtc = null)
    {
        if (ReferenceEquals(source, target)) throw new TreasuryDomainException("مبدأ و مقصد انتقال باید متفاوت باشند.", "TREASURY_TRANSFER_SAME_RESOURCE");
        EnsureActive(target.IsActive, target.IsDeleted, "صندوق مقصد غیرفعال است.");
        source.TransferOut(amount, target.Id);
        target.TransferIn(amount, source.Id);
        return TreasuryOperation.Transfer(amount, partyId, source.Id.Value, target.Id.Value, occurredOnUtc);
    }

    public static TreasuryOperation Transfer(BankAccount source, BankAccount target, Money amount, PartyId partyId, DateTimeOffset? occurredOnUtc = null)
    {
        if (ReferenceEquals(source, target)) throw new TreasuryDomainException("مبدأ و مقصد انتقال باید متفاوت باشند.", "TREASURY_TRANSFER_SAME_RESOURCE");
        EnsureActive(target.IsActive, target.IsDeleted, "حساب مقصد غیرفعال است.");
        source.TransferOut(amount, target.Id);
        target.TransferIn(amount, source.Id);
        return TreasuryOperation.Transfer(amount, partyId, source.Id.Value, target.Id.Value, occurredOnUtc);
    }

    public static TreasuryOperation Transfer(CashBox source, BankAccount target, Money amount, PartyId partyId, DateTimeOffset? occurredOnUtc = null)
    {
        if (source.Id.Value == target.Id.Value) throw new TreasuryDomainException("مبدأ و مقصد انتقال باید متفاوت باشند.", "TREASURY_TRANSFER_SAME_RESOURCE");
        EnsureActive(target.IsActive, target.IsDeleted, "حساب مقصد غیرفعال است.");
        source.TransferOut(amount, target.Id.Value);
        target.TransferIn(amount, source.Id.Value);
        return TreasuryOperation.Transfer(amount, partyId, source.Id.Value, target.Id.Value, occurredOnUtc);
    }

    public static TreasuryOperation Transfer(BankAccount source, CashBox target, Money amount, PartyId partyId, DateTimeOffset? occurredOnUtc = null)
    {
        if (source.Id.Value == target.Id.Value) throw new TreasuryDomainException("مبدأ و مقصد انتقال باید متفاوت باشند.", "TREASURY_TRANSFER_SAME_RESOURCE");
        EnsureActive(target.IsActive, target.IsDeleted, "صندوق مقصد غیرفعال است.");
        source.TransferOut(amount, target.Id.Value);
        target.TransferIn(amount, source.Id.Value);
        return TreasuryOperation.Transfer(amount, partyId, source.Id.Value, target.Id.Value, occurredOnUtc);
    }

    public static Expense RecordPaidExpense(CashBox source, Money amount, PartyId partyId, Guid? referenceDocumentId = null)
    {
        source.Pay(amount, partyId, referenceDocumentId);
        return Expense.RecordPaid(amount, partyId, referenceDocumentId);
    }

    public static Expense RecordPaidExpense(BankAccount source, Money amount, PartyId partyId, Guid? referenceDocumentId = null)
    {
        source.Pay(amount, partyId, referenceDocumentId);
        return Expense.RecordPaid(amount, partyId, referenceDocumentId);
    }

    public static Expense RecordCreditExpense(Money amount, PartyId partyId, Guid? referenceDocumentId = null) =>
        Expense.RecordCredit(amount, partyId, referenceDocumentId);

    public static TreasuryOperation SettleCreditExpense(CashBox source, Expense expense, DateTimeOffset? occurredOnUtc = null)
    {
        EnsureCredit(expense);
        source.Pay(expense.OutstandingAmount, expense.PartyId, expense.ReferenceDocumentId);
        var amount = expense.OutstandingAmount;
        expense.Settle(amount);
        return TreasuryOperation.Pay(amount, expense.PartyId, source.Id.Value, expense.ReferenceDocumentId, occurredOnUtc);
    }

    public static TreasuryOperation SettleCreditExpense(BankAccount source, Expense expense, DateTimeOffset? occurredOnUtc = null)
    {
        EnsureCredit(expense);
        source.Pay(expense.OutstandingAmount, expense.PartyId, expense.ReferenceDocumentId);
        var amount = expense.OutstandingAmount;
        expense.Settle(amount);
        return TreasuryOperation.Pay(amount, expense.PartyId, source.Id.Value, expense.ReferenceDocumentId, occurredOnUtc);
    }

    private static void EnsureCredit(Expense expense)
    {
        if (expense.Status != Enums.ExpenseSettlementStatus.Credit)
            throw new TreasuryDomainException("این هزینه قبلاً تسویه شده است.", "TREASURY_EXPENSE_ALREADY_SETTLED");
    }

    private static void EnsureActive(bool isActive, bool isDeleted, string message)
    {
        if (!isActive || isDeleted) throw new TreasuryDomainException(message, "TREASURY_TRANSFER_TARGET_INACTIVE");
    }
}
