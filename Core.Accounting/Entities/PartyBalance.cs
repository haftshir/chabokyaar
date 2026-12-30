using Core.Accounting.Exceptions;
using Core.SharedKernel;
using Core.SharedKernel.Ids;

namespace Core.Accounting.Entities;

public sealed class PartyBalance
{
    public PartyBalance(PartyId partyId)
    {
        if (partyId == default)
            throw new AccountingDomainException("شناسهٔ طرف‌حساب الزامی است.");
        PartyId = partyId;
    }

    public PartyId PartyId { get; }
    public Money Receivable { get; private set; } = Money.Zero;
    public Money Payable { get; private set; } = Money.Zero;
    public Money NetReceivable => Receivable - Payable;

    public void AddReceivable(decimal rials) => Receivable += Positive(rials);
    public void AddPayable(decimal rials) => Payable += Positive(rials);

    public void ReduceReceivable(decimal rials) => Receivable -= PositiveReduction(rials, Receivable);

    public void ReducePayable(decimal rials) => Payable -= PositiveReduction(rials, Payable);

    public void ApplyReceivablePayment(decimal rials)
    {
        if (rials <= 0m) throw new AccountingDomainException("مبلغ دریافت باید مثبت باشد.");
        var settled = Math.Min(rials, Receivable.Rials);
        var nextPayable = Payable + Money.FromRials(rials - settled);
        Receivable -= Money.FromRials(settled);
        Payable = nextPayable;
    }

    public void ApplyPayablePayment(decimal rials)
    {
        if (rials <= 0m) throw new AccountingDomainException("مبلغ پرداخت باید مثبت باشد.");
        var settled = Math.Min(rials, Payable.Rials);
        var nextReceivable = Receivable + Money.FromRials(rials - settled);
        Payable -= Money.FromRials(settled);
        Receivable = nextReceivable;
    }

    private static Money Positive(decimal rials) => rials < 0m
        ? throw new AccountingDomainException("ماندهٔ طرف‌حساب نمی‌تواند منفی باشد.")
        : Money.FromRials(rials);

    private static Money PositiveReduction(decimal rials, Money current)
    {
        if (rials <= 0m || rials > current.Rials)
            throw new AccountingDomainException("کاهش ماندهٔ طرف‌حساب از مقدار موجود بیشتر است.");
        return Money.FromRials(rials);
    }
}
