using Core.Accounting.Entities;
using Core.Accounting.Enums;
using Core.Accounting.Exceptions;
using Core.SharedKernel;
using Core.SharedKernel.Ids;

namespace Core.Accounting.Services;

public enum OwnerWithdrawalWarning
{
    None,
    ExceedsEquity,
    EquityUnavailable
}

public static class OwnerAccounting
{
    public static OwnerWithdrawalWarning AssessWithdrawal(Money amount, Money? ownerEquity)
    {
        if (amount.Rials <= 0m)
            throw new AccountingDomainException("مبلغ برداشت مالک باید مثبت باشد.");
        if (ownerEquity is null)
            return OwnerWithdrawalWarning.EquityUnavailable;
        return amount.Rials > ownerEquity.Value.Rials
            ? OwnerWithdrawalWarning.ExceedsEquity
            : OwnerWithdrawalWarning.None;
    }

    public static JournalEntry CreateContribution(FiscalYear year, DateOnly date, Guid movementId,
        LedgerAccountId resourceAccountId, Money amount, AccountingDefaults defaults) =>
        CreateEntry(year, date, movementId, resourceAccountId, amount, defaults, isWithdrawal: false);

    public static JournalEntry CreateWithdrawal(FiscalYear year, DateOnly date, Guid movementId,
        LedgerAccountId resourceAccountId, Money amount, AccountingDefaults defaults) =>
        CreateEntry(year, date, movementId, resourceAccountId, amount, defaults, isWithdrawal: true);

    private static JournalEntry CreateEntry(FiscalYear year, DateOnly date, Guid movementId,
        LedgerAccountId resourceAccountId, Money amount, AccountingDefaults defaults, bool isWithdrawal)
    {
        ArgumentNullException.ThrowIfNull(defaults);
        if (movementId == Guid.Empty || resourceAccountId.Value == Guid.Empty || amount.Rials <= 0m)
            throw new AccountingDomainException("مشخصات سند مالی مالک نامعتبر است.");

        var ownerAccount = defaults.Accounts[isWithdrawal ? SystemAccountKind.OwnerWithdrawal : SystemAccountKind.OwnerContribution].Id;
        if (ownerAccount == resourceAccountId)
            throw new AccountingDomainException("حساب منبع و حساب مالک باید متفاوت باشند.");

        var entry = JournalEntry.Create(year, date, isWithdrawal ? "برداشت مالک" : "آورده مالک", movementId);
        var debitAccount = isWithdrawal ? ownerAccount : resourceAccountId;
        var creditAccount = isWithdrawal ? resourceAccountId : ownerAccount;
        entry.AddLine(JournalLine.Debit(1, debitAccount, amount.Rials, referenceDocumentId: movementId));
        entry.AddLine(JournalLine.Credit(2, creditAccount, amount.Rials, referenceDocumentId: movementId));
        return entry;
    }
}
