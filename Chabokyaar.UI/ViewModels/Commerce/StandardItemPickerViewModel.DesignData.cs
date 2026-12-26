using Chabokyaar.Application.Modules.Commerce.DTOs;

namespace Chabokyaar.UI.ViewModels.Commerce;

public sealed partial class StandardItemPickerViewModel
{
    partial void LoadDesignData()
    {
        Items =
        [
            new(new SalesCatalogCardDto(
                Guid.NewGuid(), null, "اسپری دئودورانت نیوآ ۲۰۰ میل", "Nivea", "",
                SalesCatalogGroup.StandardItem, null, false, 1_850_000m, 24m, [], 200m))
        ];
        SelectedItem = Items[0];
        Loaded = true;
    }
}
