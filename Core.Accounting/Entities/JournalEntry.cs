using Core.Accounting.Enums;
using Core.Accounting.Exceptions;

namespace Core.Accounting.Entities;

public sealed class JournalEntry
{
    private readonly List<JournalLine> _lines = [];
    private JournalEntry? _originalEntry;
    private JournalEntryStatus? _originalStatusAfterPosting;

    private JournalEntry(Guid id, FiscalYear fiscalYear, DateOnly entryDate, string description, Guid? referenceDocumentId)
    {
        Id = id;
        FiscalYearId = fiscalYear.Id;
        EntryDate = entryDate;
        Description = description;
        ReferenceDocumentId = referenceDocumentId;
        Status = JournalEntryStatus.Draft;
    }

    public Guid Id { get; }
    public Guid FiscalYearId { get; }
    public DateOnly EntryDate { get; }
    public string Description { get; }
    public Guid? ReferenceDocumentId { get; }
    public JournalEntryStatus Status { get; private set; }
    public IReadOnlyList<JournalLine> Lines => _lines.AsReadOnly();
    public decimal TotalDebitRials => _lines.Sum(line => line.DebitRials);
    public decimal TotalCreditRials => _lines.Sum(line => line.CreditRials);

    public static JournalEntry Create(FiscalYear fiscalYear, DateOnly entryDate, string description,
        Guid? referenceDocumentId = null)
    {
        ArgumentNullException.ThrowIfNull(fiscalYear);
        fiscalYear.EnsureOpen(entryDate);
        if (string.IsNullOrWhiteSpace(description))
            throw new AccountingDomainException("شرح سند الزامی است.");
        return new JournalEntry(Guid.NewGuid(), fiscalYear, entryDate, description.Trim(), referenceDocumentId);
    }

    public void AddLine(JournalLine line)
    {
        ArgumentNullException.ThrowIfNull(line);
        EnsureDraft();
        if (_lines.Any(existing => existing.LineNumber == line.LineNumber))
            throw new AccountingDomainException("شماره خط سند تکراری است.");
        _lines.Add(line);
    }

    public void Post(FiscalYear fiscalYear)
    {
        ArgumentNullException.ThrowIfNull(fiscalYear);
        EnsureDraft();
        if (fiscalYear.Id != FiscalYearId)
            throw new AccountingDomainException("سال مالی سند با سال مالی انتخاب‌شده یکسان نیست.");
        fiscalYear.EnsureOpen(EntryDate);
        if (_lines.Count < 2 || TotalDebitRials != TotalCreditRials || TotalDebitRials <= 0m)
            throw new AccountingDomainException("مجموع بدهکار و بستانکار سند باید برابر و بزرگ‌تر از صفر باشد.");
        if (_originalEntry is not null && _originalEntry.Status != JournalEntryStatus.Posted)
            throw new AccountingDomainException("سند اصلی قبلاً اصلاح یا معکوس شده است.");
        Status = JournalEntryStatus.Posted;
        if (_originalEntry is not null)
            _originalEntry.Status = _originalStatusAfterPosting!.Value;
    }

    public JournalEntry CreateReversal(FiscalYear fiscalYear, DateOnly entryDate, string description)
    {
        if (Status != JournalEntryStatus.Posted)
            throw new AccountingDomainException("فقط سند قطعی قابل معکوس‌کردن است.");

        var reversal = Create(fiscalYear, entryDate, description, Id);
        foreach (var line in Lines)
            reversal.AddLine(line.DebitRials > 0m
                ? JournalLine.Credit(line.LineNumber, line.AccountId, line.DebitRials, line.PartyId, Id)
                : JournalLine.Debit(line.LineNumber, line.AccountId, line.CreditRials, line.PartyId, Id));
        reversal._originalEntry = this;
        reversal._originalStatusAfterPosting = JournalEntryStatus.Reversed;
        return reversal;
    }

    public static JournalEntry CreateAdjustment(JournalEntry original, FiscalYear fiscalYear, DateOnly entryDate,
        string description)
    {
        ArgumentNullException.ThrowIfNull(original);
        if (original.Status != JournalEntryStatus.Posted)
            throw new AccountingDomainException("اصلاح فقط برای سند قطعی انجام می‌شود.");
        var adjustment = Create(fiscalYear, entryDate, description, original.Id);
        foreach (var line in original.Lines)
            adjustment.AddLine(line.DebitRials > 0m
                ? JournalLine.Credit(line.LineNumber, line.AccountId, line.DebitRials, line.PartyId, original.Id)
                : JournalLine.Debit(line.LineNumber, line.AccountId, line.CreditRials, line.PartyId, original.Id));
        adjustment._originalEntry = original;
        adjustment._originalStatusAfterPosting = JournalEntryStatus.Adjusted;
        return adjustment;
    }

    private void EnsureDraft()
    {
        if (Status != JournalEntryStatus.Draft)
            throw new AccountingDomainException("سند قطعی، معکوس یا تعدیل‌شده قابل ویرایش نیست.");
    }
}
