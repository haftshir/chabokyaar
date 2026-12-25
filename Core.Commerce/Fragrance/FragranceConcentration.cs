using Core.Commerce.Exceptions;

namespace Core.Commerce.Fragrance;

public enum FragranceConcentration
{
    EauDeToilette = 20,
    Parfum = 40,
    EauDeParfum = 60,
    ExtraitEauDeParfum = 80,
    PureEssence = 100
}

public sealed record FragranceBatch
{
    public FragranceBatch(decimal bottleVolumeMl, FragranceConcentration concentration, int bottleCount)
    {
        if (bottleVolumeMl <= 0m || bottleCount <= 0)
            throw new CommerceDomainException("ظرفیت و تعداد بطری باید بیشتر از صفر باشند.");

        var title = concentration switch
        {
            FragranceConcentration.EauDeToilette => "ادیو تویلت",
            FragranceConcentration.Parfum => "پرفیوم",
            FragranceConcentration.EauDeParfum => "ادیو پرفیوم",
            FragranceConcentration.ExtraitEauDeParfum => "اکسترا ادیو پرفیوم",
            FragranceConcentration.PureEssence => "اسانس خالص",
            _ => throw new CommerceDomainException("غلظت انتخاب‌شده در فهرست غلظت‌های فروشگاه نیست.")
        };

        BottleVolumeMl = bottleVolumeMl;
        Concentration = concentration;
        ConcentrationTitle = title;
        BottleCount = bottleCount;
        var totalVolume = bottleVolumeMl * bottleCount;
        EssenceVolumeMl = totalVolume * ((decimal)concentration / 100m);
        FixativeVolumeMl = totalVolume - EssenceVolumeMl;
    }

    public decimal BottleVolumeMl { get; }
    public FragranceConcentration Concentration { get; }
    public string ConcentrationTitle { get; }
    public int BottleCount { get; }
    public decimal EssenceVolumeMl { get; }
    public decimal FixativeVolumeMl { get; }
}
