using Chabokyaar.Application.Modules.Commerce.DTOs;

namespace Chabokyaar.UI.ViewModels.Commerce;

public sealed partial class EssenceQualityPickerViewModel
{
    partial void LoadDesignData()
    {
        EssenceTitle = "کرید اونتوس";
        Brand = "Creed";
        Qualities =
        [
            new(new SalesEssenceQualityDto(Guid.NewGuid(), "A++", 180m, 120_000m, 180_000m)),
            new(new SalesEssenceQualityDto(Guid.NewGuid(), "A+", 240m, 95_000m, 145_000m))
        ];
        SelectedQuality = Qualities[0];
        Loaded = true;
    }
}
