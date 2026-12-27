using Chabokyaar.Application.Modules.Commerce.DTOs;
using Core.Catalog.ValueObjects;

namespace Chabokyaar.UI.ViewModels.Commerce;

public sealed partial class PurchaseCatalogPickerViewModel
{
    private void LoadDesignData()
    {
        _allItems =
        [
            new PurchaseCatalogItemDto(Guid.NewGuid(), "اونتوس کرید", "Creed", CatalogItemKind.Essence, "گرم", "A++", 120m, 500_000m, true),
            new PurchaseCatalogItemDto(Guid.NewGuid(), "ساواج دیور", "Dior", CatalogItemKind.Essence, "گرم", "A+", 0m, 420_000m, true)
        ];
        BrandOptions.Add("Creed");
        BrandOptions.Add("Dior");
        ApplyFilters();
        SelectedItem = Items.FirstOrDefault();
    }
}
