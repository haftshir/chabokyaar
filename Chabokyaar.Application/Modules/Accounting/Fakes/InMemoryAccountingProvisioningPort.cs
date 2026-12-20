using Chabokyaar.Application.Modules.Accounting.Ports;
using Core.Accounting.Entities;
using Core.Accounting.Enums;
using Core.Accounting.Services;
using Core.SharedKernel.Ids;

namespace Chabokyaar.Application.Modules.Accounting.Fakes;

public sealed class InMemoryAccountingProvisioningPort : IAccountingProvisioningPort
{
    public Account ProvisionTreasurySubAccount(AccountingDefaults defaults, Guid resourceId, string title,
        SystemAccountKind resourceKind) => defaults.AddTreasuryResourceSubAccount(resourceId, title, resourceKind);

    public JournalEntry CreateOpeningEntry(AccountingDefaults defaults, FiscalYear fiscalYear, Guid resourceId,
        LedgerAccountId resourceAccountId, decimal amountRials, DateOnly date, string description)
    {
        var entry = JournalEntry.Create(fiscalYear, date, description, resourceId);
        entry.AddLine(JournalLine.Debit(1, resourceAccountId, amountRials, referenceDocumentId: resourceId));
        entry.AddLine(JournalLine.Credit(2, defaults.Accounts[SystemAccountKind.Capital].Id, amountRials,
            referenceDocumentId: resourceId));
        entry.Post(fiscalYear);
        return entry;
    }
}
