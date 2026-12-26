using Core.Commerce.Exceptions;
using Core.SharedKernel;

namespace Core.Commerce.ValueObjects;

public sealed record Discount
{
    private Discount(Money? fixedAmount, decimal? percentage)
    {
        FixedAmount = fixedAmount;
        Percentage = percentage;
    }

    public Money? FixedAmount { get; }
    public decimal? Percentage { get; }

    public static Discount None { get; } = new(Money.Zero, null);

    public static Discount Fixed(Money amount)
    {
        if (amount.Rials < 0m)
            throw new CommerceDomainException("مبلغ تخفیف نمی‌تواند منفی باشد.");

        return new Discount(amount, null);
    }

    public static Discount Percent(decimal percentage)
    {
        if (percentage is < 0m or > 100m)
            throw new CommerceDomainException("درصد تخفیف باید بین صفر و صد باشد.");

        return new Discount(null, percentage);
    }

    internal Money Calculate(Money grossAmount)
    {
        var amount = FixedAmount ?? grossAmount * (Percentage.GetValueOrDefault() / 100m);
        if (amount.Rials > grossAmount.Rials)
            throw new CommerceDomainException("مبلغ تخفیف نمی‌تواند از جمع کل پس از مالیات بیشتر باشد.");

        return amount;
    }
}
