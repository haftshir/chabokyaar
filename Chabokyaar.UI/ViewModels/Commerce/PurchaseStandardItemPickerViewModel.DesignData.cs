using Chabokyaar.Application.Modules.Commerce.DTOs;
using Core.Catalog.ValueObjects;

namespace Chabokyaar.UI.ViewModels.Commerce;

public sealed partial class PurchaseStandardItemPickerViewModel
{
    private void LoadDesignData()
    {
        _allItems =
        [
            new PurchaseCatalogItemDto(Guid.NewGuid(), "مام رول اکتیو ۵۰میل", "Nivea", CatalogItemKind.Other, "عدد", null, 18m, 95_000m, true),
            new PurchaseCatalogItemDto(Guid.NewGuid(), "بطری کریستال ۵۰میل", "پارس شیشه", CatalogItemKind.Bottle, "عدد", null, 0m, 35_000m, true)
        ];
        ApplyFilters();
    }
}
