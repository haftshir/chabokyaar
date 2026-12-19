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

    public void AddReceivable(decimal rials) => Receivable += Positive(rials);
    public void AddPayable(decimal rials) => Payable += Positive(rials);

    private static Money Positive(decimal rials) => rials < 0m
        ? throw new AccountingDomainException("ماندهٔ طرف‌حساب نمی‌تواند منفی باشد.")
        : Money.FromRials(rials);
}
