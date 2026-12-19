using Core.Treasury.Entities;
using Core.Treasury.Exceptions;

namespace Core.Treasury.Services;

public static class TreasuryDefaultsPolicy
{
    public static void SetCashBoxDefault(IEnumerable<CashBox> cashBoxes, CashBox selected)
    {
        var items = cashBoxes.ToList();
        if (!items.Contains(selected))
            throw new TreasuryDomainException("صندوق انتخاب‌شده در مجموعه وجود ندارد.", "TREASURY_DEFAULT_RESOURCE_NOT_FOUND");
        foreach (var cashBox in items) cashBox.SetDefault(ReferenceEquals(cashBox, selected));
    }

    public static void SetPosDefault(IEnumerable<PosTerminal> terminals, PosTerminal selected)
    {
        var items = terminals.ToList();
        if (!items.Contains(selected))
            throw new TreasuryDomainException("کارتخوان انتخاب‌شده در مجموعه وجود ندارد.", "TREASURY_DEFAULT_RESOURCE_NOT_FOUND");
        foreach (var terminal in items) terminal.SetDefault(ReferenceEquals(terminal, selected));
    }
}
