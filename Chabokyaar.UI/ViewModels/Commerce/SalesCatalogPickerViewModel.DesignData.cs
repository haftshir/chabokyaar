using Chabokyaar.Application.Modules.Commerce.DTOs;

namespace Chabokyaar.UI.ViewModels.Commerce;

public sealed partial class SalesCatalogPickerViewModel
{
    partial void LoadDesignData()
    {
        Group = SalesCatalogGroup.Essence;
        BrandOptions = ["همه", "Creed", "Dior"];
        FamilyOptions = ["همه", "چوبی و میوه‌ای", "خنک و ادویه‌ای"];
        SelectedBrand = "همه";
        SelectedFamily = "همه";

        var quality = new SalesEssenceQualityDto(Guid.NewGuid(), "A++", 180m, 120_000m, 180_000m);
        Cards =
        [
            new(new SalesCatalogCardDto(
                Guid.NewGuid(), 101, "کرید اونتوس", "Creed", "چوبی و میوه‌ای",
                SalesCatalogGroup.Essence, null, false, 180_000m, 180m, [quality], null))
        ];
        SelectedCard = Cards[0];
        SelectedQuality = quality;
        Bottles = [new(new SalesBottleOptionDto(Guid.NewGuid(), "شیشه کریستال ۵۰ میل", 50m, 450_000m, 12m))];
        SelectedBottle = Bottles[0];
        Concentrations =
        [
            new(new SalesConcentrationPriceDto("40", "۴۰٪", 20m, 20m, 30m, 4_050_000m, true, null)),
            new(new SalesConcentrationPriceDto("60", "۶۰٪", 30m, 30m, 20m, 5_850_000m, true, null))
        ];
        SelectedConcentration = Concentrations[1];
        Loaded = true;
    }
}
