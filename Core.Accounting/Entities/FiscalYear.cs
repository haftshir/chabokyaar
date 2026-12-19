using Core.Accounting.Exceptions;

namespace Core.Accounting.Entities;

public sealed class FiscalYear
{
    private FiscalYear(Guid id, string title, DateOnly startDate, DateOnly endDate)
    {
        Id = id;
        Title = title;
        StartDate = startDate;
        EndDate = endDate;
    }

    public Guid Id { get; }
    public string Title { get; }
    public DateOnly StartDate { get; }
    public DateOnly EndDate { get; }
    public bool IsClosed { get; private set; }
    public bool IsOpen => !IsClosed;

    public static FiscalYear Create(string title, DateOnly startDate)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new AccountingDomainException("عنوان سال مالی الزامی است.");
        return new FiscalYear(Guid.NewGuid(), title.Trim(), startDate, startDate.AddYears(1).AddDays(-1));
    }

    public static FiscalYear Create(string title, DateOnly startDate, DateOnly endDate)
    {
        if (endDate < startDate)
            throw new AccountingDomainException("پایان سال مالی نمی‌تواند پیش از شروع آن باشد.");
        if (string.IsNullOrWhiteSpace(title))
            throw new AccountingDomainException("عنوان سال مالی الزامی است.");
        if (endDate != startDate.AddYears(1).AddDays(-1))
            throw new AccountingDomainException("سال مالی باید دقیقاً دوازده ماه از تاریخ شروع باشد.");
        return new FiscalYear(Guid.NewGuid(), title.Trim(), startDate, endDate);
    }

    public void Close()
    {
        if (IsClosed)
            throw new AccountingDomainException("سال مالی قبلاً بسته شده است.");
        IsClosed = true;
    }

    public void EnsureOpen(DateOnly entryDate)
    {
        if (IsClosed)
            throw new AccountingDomainException("دورهٔ مالی بسته است و سند جدید نمی‌پذیرد.");
        if (entryDate < StartDate || entryDate > EndDate)
            throw new AccountingDomainException("تاریخ سند خارج از دورهٔ مالی است.");
    }
}
