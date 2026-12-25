using Core.Commerce.Exceptions;

namespace Core.Commerce.ValueObjects;

public sealed record InvoiceTaxRate
{
    public InvoiceTaxRate(decimal percentage)
    {
        if (percentage is < 0m or > 100m)
            throw new CommerceDomainException("نرخ مالیات فاکتور باید بین صفر و صد باشد.");

        Percentage = percentage;
    }

    public static InvoiceTaxRate None { get; } = new(0m);
    public decimal Percentage { get; }
}
