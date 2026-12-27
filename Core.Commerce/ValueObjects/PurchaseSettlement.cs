using Core.Commerce.Exceptions;
using Core.SharedKernel;

namespace Core.Commerce.ValueObjects;

public sealed record PurchaseSettlement
{
    public PurchaseSettlement(
        Money totalPayable,
        Money cashOrBankPaid,
        Money payableChequeAmount,
        Money previousSupplierDebt,
        bool allowAdvancePrepayment = false)
    {
        if (totalPayable.Rials < 0m || cashOrBankPaid.Rials < 0m || payableChequeAmount.Rials < 0m || previousSupplierDebt.Rials < 0m)
            throw new CommerceDomainException("مبالغ تسویهٔ خرید نمی‌تواند منفی باشد.");

        var totalPaid = cashOrBankPaid + payableChequeAmount;
        var excess = totalPaid.Rials > totalPayable.Rials
            ? totalPaid - totalPayable
            : Money.Zero;

        if (excess.Rials > previousSupplierDebt.Rials && !allowAdvancePrepayment)
            throw new CommerceDomainException("مبلغ پرداخت مازاد از بدهی قبلی تأمین‌کننده بیشتر است؛ برای ثبت پیش‌پرداخت تأیید صریح لازم است.");

        TotalPayable = totalPayable;
        CashOrBankPaid = cashOrBankPaid;
        PayableChequeAmount = payableChequeAmount;
        PreviousSupplierDebt = previousSupplierDebt;
        AllowAdvancePrepayment = allowAdvancePrepayment;
        TotalPaid = totalPaid;
        CreditRemaining = totalPaid.Rials < totalPayable.Rials
            ? totalPayable - totalPaid
            : Money.Zero;
        ExcessDebtPayment = excess;
        TotalSupplierLiability = CreditRemaining + payableChequeAmount;
    }

    public Money TotalPayable { get; }
    public Money CashOrBankPaid { get; }
    public Money PayableChequeAmount { get; }
    public Money PreviousSupplierDebt { get; }
    public bool AllowAdvancePrepayment { get; }
    public Money TotalPaid { get; }
    public Money CreditRemaining { get; }
    public Money ExcessDebtPayment { get; }
    public Money TotalSupplierLiability { get; }
}
