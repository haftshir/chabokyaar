using Core.Accounting.Exceptions;
using Core.SharedKernel.Ids;

namespace Core.Accounting.Entities;

public sealed class JournalLine
{
    private JournalLine(int lineNumber, LedgerAccountId accountId, decimal debitRials, decimal creditRials,
        PartyId? partyId, Guid? referenceDocumentId)
    {
        LineNumber = lineNumber;
        AccountId = accountId;
        DebitRials = debitRials;
        CreditRials = creditRials;
        PartyId = partyId;
        ReferenceDocumentId = referenceDocumentId;
    }

    public int LineNumber { get; }
    public LedgerAccountId AccountId { get; }
    public decimal DebitRials { get; }
    public decimal CreditRials { get; }
    public PartyId? PartyId { get; }
    public Guid? ReferenceDocumentId { get; }

    public static JournalLine Debit(int lineNumber, LedgerAccountId accountId, decimal amountRials,
        PartyId? partyId = null, Guid? referenceDocumentId = null) =>
        Create(lineNumber, accountId, amountRials, 0m, partyId, referenceDocumentId);

    public static JournalLine Credit(int lineNumber, LedgerAccountId accountId, decimal amountRials,
        PartyId? partyId = null, Guid? referenceDocumentId = null) =>
        Create(lineNumber, accountId, 0m, amountRials, partyId, referenceDocumentId);

    private static JournalLine Create(int lineNumber, LedgerAccountId accountId, decimal debitRials, decimal creditRials,
        PartyId? partyId, Guid? referenceDocumentId)
    {
        if (lineNumber < 1 || accountId == default || debitRials < 0m || creditRials < 0m ||
            (debitRials == 0m && creditRials == 0m) || (debitRials > 0m && creditRials > 0m))
            throw new AccountingDomainException("هر خط سند باید دقیقاً یک مبلغ بدهکار یا بستانکار مثبت داشته باشد.");
        return new JournalLine(lineNumber, accountId, debitRials, creditRials, partyId, referenceDocumentId);
    }
}
