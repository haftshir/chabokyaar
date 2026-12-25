using Core.Commerce.Exceptions;
using Core.Commerce.ValueObjects;

namespace Core.Commerce.Fragrance;

public enum StockComponent { ReadyItem, Essence, Bottle, Fixative }

public sealed record EssenceRequirement(CatalogItemId ItemId, decimal RequiredMl);

public sealed record StockShortage(
    StockComponent Component,
    CatalogItemId ItemId,
    decimal Required,
    decimal Available)
{
    public decimal Missing => Required - Available;
}

public sealed class SaleAvailability
{
    private SaleAvailability(List<StockShortage> shortages)
    {
        Shortages = shortages.AsReadOnly();
    }

    public IReadOnlyList<StockShortage> Shortages { get; }
    public bool CanSell => Shortages.Count == 0;

    public static SaleAvailability EvaluateReadyItem(CatalogItemId itemId, int count, decimal available)
    {
        if (count <= 0)
            throw new CommerceDomainException("تعداد قلم آماده باید بیشتر از صفر باشد.");

        var shortages = new List<StockShortage>();
        AddShortage(shortages, StockComponent.ReadyItem, itemId, count, available);
        return new SaleAvailability(shortages);
    }

    public static SaleAvailability EvaluateCustomBatch(
        FragranceBatch batch,
        IEnumerable<EssenceRequirement> essences,
        CatalogItemId bottleId,
        CatalogItemId? fixativeId,
        IReadOnlyDictionary<CatalogItemId, decimal> availableStock)
    {
        ArgumentNullException.ThrowIfNull(batch);
        ArgumentNullException.ThrowIfNull(essences);
        ArgumentNullException.ThrowIfNull(availableStock);

        var components = essences.ToArray();
        if (components.Length == 0 ||
            components.Any(component => component.RequiredMl <= 0m) ||
            components.Sum(component => component.RequiredMl) != batch.EssenceVolumeMl)
        {
            throw new CommerceDomainException("جمع مقدار اسانس‌های انتخاب‌شده باید با نیاز غلظت برابر باشد.");
        }

        var shortages = new List<StockShortage>();
        foreach (var essenceGroup in components.GroupBy(component => component.ItemId))
        {
            var itemId = essenceGroup.Key;
            var required = essenceGroup.Sum(component => component.RequiredMl);
            AddShortage(shortages, StockComponent.Essence, itemId, required, availableStock.GetValueOrDefault(itemId));
        }

        AddShortage(shortages, StockComponent.Bottle, bottleId, batch.BottleCount, availableStock.GetValueOrDefault(bottleId));

        if (batch.FixativeVolumeMl > 0m)
        {
            var itemId = fixativeId ?? throw new CommerceDomainException("انتخاب فیکساتور برای این غلظت الزامی است.");
            AddShortage(shortages, StockComponent.Fixative, itemId, batch.FixativeVolumeMl, availableStock.GetValueOrDefault(itemId));
        }

        return new SaleAvailability(shortages);
    }

    private static void AddShortage(
        List<StockShortage> shortages, StockComponent component, CatalogItemId itemId, decimal required, decimal available)
    {
        if (itemId.Value == Guid.Empty || available < 0m)
            throw new CommerceDomainException("شناسهٔ قلم و مقدار قابل برداشت معتبر لازم است.");

        if (available < required)
            shortages.Add(new StockShortage(component, itemId, required, available));
    }
}
