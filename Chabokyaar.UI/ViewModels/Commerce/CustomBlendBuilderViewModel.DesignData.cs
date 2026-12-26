using Chabokyaar.Application.Modules.Commerce.DTOs;

namespace Chabokyaar.UI.ViewModels.Commerce;

public sealed partial class CustomBlendBuilderViewModel
{
    partial void LoadDesignData()
    {
        Bottles = [new(new SalesBottleOptionDto(Guid.NewGuid(), "شیشه کریستال ۵۰ میل", 50m, 450_000m, 12m))];
        SelectedBottle = Bottles[0];
        Ingredients.Add(new CustomBlendIngredientRow(Guid.NewGuid(), "کرید اونتوس", "A++", 15m));
        Ingredients.Add(new CustomBlendIngredientRow(Guid.NewGuid(), "دیور ساواج", "A+", 10m));
        Preview = new CustomBlendPreviewDto(
            SelectedBottle.Dto.CatalogItemId,
            SelectedBottle.Title,
            50m,
            25m,
            25m,
            4_600_000m,
            true,
            [],
            []);
        Loaded = true;
    }
}
