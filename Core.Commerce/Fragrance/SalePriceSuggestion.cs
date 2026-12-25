using Core.Commerce.Exceptions;
using Core.SharedKernel;

namespace Core.Commerce.Fragrance;

public sealed record EssencePriceInput(decimal QuantityMl, Money ReplacementPricePerMl, decimal MarkupPercent);

public static class SalePriceSuggestion
{
    public static Money ForCatalogItem(Money replacementPrice, decimal markupPercent)
    {
        if (replacementPrice.Rials < 0m || markupPercent < 0m)
            throw new CommerceDomainException("قیمت جایگزینی و درصد افزایش قیمت نمی‌توانند منفی باشند.");

        return replacementPrice * (1m + markupPercent / 100m);
    }

    public static Money ForBlendBottle(
        Money bottleReplacementPrice, IEnumerable<EssencePriceInput> essenceInputs)
    {
        ArgumentNullException.ThrowIfNull(essenceInputs);
        if (bottleReplacementPrice.Rials < 0m)
            throw new CommerceDomainException("قیمت جایگزینی بطری نمی‌تواند منفی باشد.");

        var essences = essenceInputs.ToArray();
        if (essences.Length == 0)
            throw new CommerceDomainException("برای محاسبهٔ قیمت ترکیب دست‌کم یک اسانس لازم است.");

        var price = bottleReplacementPrice;
        foreach (var essence in essences)
        {
            if (essence.QuantityMl <= 0m)
                throw new CommerceDomainException("مقدار اسانس برای قیمت‌گذاری باید بیشتر از صفر باشد.");

            var essencePrice = ForCatalogItem(essence.ReplacementPricePerMl, essence.MarkupPercent);
            price += essencePrice * essence.QuantityMl;
        }

        return price;
    }
}
