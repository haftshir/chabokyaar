using Core.Accounting.Entities;
using Core.SharedKernel.Ids;

namespace Core.Accounting.Services;

public sealed record AutoPostingLine(
    LedgerAccountId AccountId,
    decimal DebitRials,
    decimal CreditRials,
    PartyId? PartyId = null,
    Guid? ReferenceDocumentId = null);

public sealed record AutoPostingRequest(
    DateOnly EntryDate,
    string Description,
    IReadOnlyList<AutoPostingLine> Lines,
    Guid? ReferenceDocumentId = null);

public interface IAutoPostingMapper
{
    JournalEntry Build(AutoPostingRequest request, FiscalYear fiscalYear);
}

public sealed class AutoPostingMapper : IAutoPostingMapper
{
    public JournalEntry Build(AutoPostingRequest request, FiscalYear fiscalYear)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(fiscalYear);
        var entry = JournalEntry.Create(fiscalYear, request.EntryDate, request.Description, request.ReferenceDocumentId);
        var number = 1;
        foreach (var line in request.Lines)
        {
            if (line.DebitRials > 0m && line.CreditRials > 0m || line.DebitRials < 0m || line.CreditRials < 0m || line.DebitRials == 0m && line.CreditRials == 0m)
                throw new Core.Accounting.Exceptions.AccountingDomainException("هر خط خودکار باید دقیقاً یک مبلغ بدهکار یا بستانکار مثبت داشته باشد.");
            if (line.DebitRials > 0m)
                entry.AddLine(JournalLine.Debit(number++, line.AccountId, line.DebitRials, line.PartyId, line.ReferenceDocumentId));
            else
                entry.AddLine(JournalLine.Credit(number++, line.AccountId, line.CreditRials, line.PartyId, line.ReferenceDocumentId));
        }
        return entry;
    }
}
