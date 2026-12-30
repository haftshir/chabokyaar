using Core.Accounting.Entities;
using Core.Accounting.Exceptions;
using Core.SharedKernel;

namespace Core.Accounting.Services;

public sealed record PartyBalanceSummary(Money Receivable, Money Payable, Money NetReceivable)
{
    public static PartyBalanceSummary Create(IEnumerable<PartyBalance> balances)
    {
        ArgumentNullException.ThrowIfNull(balances);
        var items = balances.ToArray();
        if (items.Select(item => item.PartyId).Distinct().Count() != items.Length)
            throw new AccountingDomainException("ماندهٔ طرف‌حساب تکراری است.");

        var receivable = Money.FromRials(items.Sum(item => item.Receivable.Rials));
        var payable = Money.FromRials(items.Sum(item => item.Payable.Rials));
        return new PartyBalanceSummary(receivable, payable, receivable - payable);
    }
}
