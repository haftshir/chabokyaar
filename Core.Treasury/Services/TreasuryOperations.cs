using Core.SharedKernel;
using Core.SharedKernel.Ids;
using Core.Treasury.Entities;
using Core.Treasury.Exceptions;
using Core.Treasury.ValueObjects;

namespace Core.Treasury.Services;

public static class TreasuryOperations
{
    public static TreasuryOperation Transfer(CashBox source, CashBox target, Money amount, DateTimeOffset? occurredOnUtc = null) =>
        Transfer(source, target, amount, default(PartyId), occurredOnUtc);

    public static TreasuryOperation Transfer(BankAccount source, BankAccount target, Money amount, DateTimeOffset? occurredOnUtc = null) =>
        Transfer(source, target, amount, default(PartyId), occurredOnUtc);

    public static TreasuryOperation Transfer(CashBox source, BankAccount target, Money amount, DateTimeOffset? occurredOnUtc = null) =>
        Transfer(source, target, amount, default(PartyId), occurredOnUtc);

    public static TreasuryOperation Transfer(BankAccount source, CashBox target, Money amount, DateTimeOffset? occurredOnUtc = null) =>
        Transfer(source, target, amount, default(PartyId), occurredOnUtc);

    public static TreasuryOperation Receive(CashBox target, Money amount, PartyId partyId, Guid? referenceDocumentId = null, DateTimeOffset? occurredOnUtc = null)
    {
        target.Receive(amount, partyId, referenceDocumentId);
        return TreasuryOperation.Receive(amount, partyId, target.Id.Value, referenceDocumentId, occurredOnUtc, PaymentDetails.Cash(target.Id.Value));
    }

    public static TreasuryOperation Receive(BankAccount target, Money amount, PartyId partyId, Guid? referenceDocumentId = null, DateTimeOffset? occurredOnUtc = null, string? trackingNumber = null)
    {
        target.Receive(amount, partyId, referenceDocumentId);
        return TreasuryOperation.Receive(amount, partyId, target.Id.Value, referenceDocumentId, occurredOnUtc, PaymentDetails.CardToCard(target.Id.Value, trackingNumber));
    }

    public static TreasuryOperation Pay(CashBox source, Money amount, PartyId partyId, Guid? referenceDocumentId = null, DateTimeOffset? occurredOnUtc = null)
    {
        source.Pay(amount, partyId, referenceDocumentId);
        return TreasuryOperation.Pay(amount, partyId, source.Id.Value, referenceDocumentId, occurredOnUtc, PaymentDetails.Cash(source.Id.Value));
    }

    public static TreasuryOperation Pay(BankAccount source, Money amount, PartyId partyId, Guid? referenceDocumentId = null, DateTimeOffset? occurredOnUtc = null, string? trackingNumber = null)
    {
        source.Pay(amount, partyId, referenceDocumentId);
        return TreasuryOperation.Pay(amount, partyId, source.Id.Value, referenceDocumentId, occurredOnUtc, PaymentDetails.CardToCard(source.Id.Value, trackingNumber));
    }

    public static TreasuryOperation Receive(BankAccount target, PosTerminal terminal, Money amount, PartyId partyId,
        string? trackingNumber = null, Guid? referenceDocumentId = null, DateTimeOffset? occurredOnUtc = null)
    {
        if (!terminal.IsActive || terminal.BankAccountId != target.Id)
            throw new TreasuryDomainException("کارتخوان فعال و متصل به حساب انتخاب‌شده نیست.", "TREASURY_POS_BANK_MISMATCH");
        var details = PaymentDetails.Pos(target.Id.Value, terminal.Id.Value, trackingNumber);
        var operation = TreasuryOperation.Receive(amount, partyId, target.Id.Value, referenceDocumentId, occurredOnUtc, details);
        target.Receive(amount, partyId, referenceDocumentId);
        return operation;
    }

    public static TreasuryOperation Receive(BankAccount target, PaymentGateway gateway, Money amount, PartyId partyId,
        string? trackingNumber = null, Guid? referenceDocumentId = null, DateTimeOffset? occurredOnUtc = null)
    {
        if (!gateway.IsActive || gateway.BankAccountId != target.Id)
            throw new TreasuryDomainException("درگاه فعال و متصل به حساب انتخاب‌شده نیست.", "TREASURY_GATEWAY_BANK_MISMATCH");
        var details = PaymentDetails.Gateway(target.Id.Value, gateway.Id.Value, trackingNumber);
        var operation = TreasuryOperation.Receive(amount, partyId, target.Id.Value, referenceDocumentId, occurredOnUtc, details);
        target.Receive(amount, partyId, referenceDocumentId);
        return operation;
    }

    public static TreasuryOperation Transfer(CashBox source, CashBox target, Money amount, PartyId partyId, DateTimeOffset? occurredOnUtc = null)
    {
        if (source.Id == target.Id) throw new TreasuryDomainException("مبدأ و مقصد انتقال باید متفاوت باشند.", "TREASURY_TRANSFER_SAME_RESOURCE");
        EnsureActive(target.IsActive, target.IsDeleted, "صندوق مقصد غیرفعال است.");
        _ = target.Balance + amount;
        source.TransferOut(amount, target.Id);
        target.TransferIn(amount, source.Id);
        return TreasuryOperation.Transfer(amount, partyId, source.Id.Value, target.Id.Value, occurredOnUtc);
    }

    public static TreasuryOperation Transfer(BankAccount source, BankAccount target, Money amount, PartyId partyId, DateTimeOffset? occurredOnUtc = null)
    {
        if (source.Id == target.Id) throw new TreasuryDomainException("مبدأ و مقصد انتقال باید متفاوت باشند.", "TREASURY_TRANSFER_SAME_RESOURCE");
        EnsureActive(target.IsActive, target.IsDeleted, "حساب مقصد غیرفعال است.");
        _ = target.Balance + amount;
        source.TransferOut(amount, target.Id);
        target.TransferIn(amount, source.Id);
        return TreasuryOperation.Transfer(amount, partyId, source.Id.Value, target.Id.Value, occurredOnUtc);
    }

    public static TreasuryOperation Transfer(CashBox source, BankAccount target, Money amount, PartyId partyId, DateTimeOffset? occurredOnUtc = null)
    {
        if (source.Id.Value == target.Id.Value) throw new TreasuryDomainException("مبدأ و مقصد انتقال باید متفاوت باشند.", "TREASURY_TRANSFER_SAME_RESOURCE");
        EnsureActive(target.IsActive, target.IsDeleted, "حساب مقصد غیرفعال است.");
        _ = target.Balance + amount;
        source.TransferOut(amount, target.Id.Value);
        target.TransferIn(amount, source.Id.Value);
        return TreasuryOperation.Transfer(amount, partyId, source.Id.Value, target.Id.Value, occurredOnUtc);
    }

    public static TreasuryOperation Transfer(BankAccount source, CashBox target, Money amount, PartyId partyId, DateTimeOffset? occurredOnUtc = null)
    {
        if (source.Id.Value == target.Id.Value) throw new TreasuryDomainException("مبدأ و مقصد انتقال باید متفاوت باشند.", "TREASURY_TRANSFER_SAME_RESOURCE");
        EnsureActive(target.IsActive, target.IsDeleted, "صندوق مقصد غیرفعال است.");
        _ = target.Balance + amount;
        source.TransferOut(amount, target.Id.Value);
        target.TransferIn(amount, source.Id.Value);
        return TreasuryOperation.Transfer(amount, partyId, source.Id.Value, target.Id.Value, occurredOnUtc);
    }

    public static Expense RecordPaidExpense(CashBox source, Money amount, string label, bool isWage = false, PartyId? partyId = null, Guid? referenceDocumentId = null) =>
        source.RecordPaidExpense(amount, label, isWage, partyId, referenceDocumentId);

    public static Expense RecordPaidExpense(BankAccount source, Money amount, string label, bool isWage = false, PartyId? partyId = null, Guid? referenceDocumentId = null) =>
        source.RecordPaidExpense(amount, label, isWage, partyId, referenceDocumentId);

    private static void EnsureActive(bool isActive, bool isDeleted, string message)
    {
        if (!isActive || isDeleted) throw new TreasuryDomainException(message, "TREASURY_TRANSFER_TARGET_INACTIVE");
    }
}
