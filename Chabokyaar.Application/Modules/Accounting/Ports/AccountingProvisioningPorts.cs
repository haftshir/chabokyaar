using Core.Accounting.Entities;
using Core.Accounting.Enums;
using Core.Accounting.Services;
using Core.SharedKernel.Ids;

namespace Chabokyaar.Application.Modules.Accounting.Ports;

public interface IAccountingProvisioningPort
{
    Account ProvisionTreasurySubAccount(AccountingDefaults defaults, Guid resourceId, string title,
        SystemAccountKind resourceKind);
    JournalEntry CreateOpeningEntry(AccountingDefaults defaults, FiscalYear fiscalYear, Guid resourceId,
        LedgerAccountId resourceAccountId, decimal amountRials, DateOnly date, string description);
}
