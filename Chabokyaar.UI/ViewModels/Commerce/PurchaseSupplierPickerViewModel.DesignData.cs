using Chabokyaar.Application.Modules.Commerce.DTOs;

namespace Chabokyaar.UI.ViewModels.Commerce;

public sealed partial class PurchaseSupplierPickerViewModel
{
    private void LoadDesignData()
    {
        _allSuppliers =
        [
            new PurchaseSupplierCardDto(Guid.NewGuid(), "پخش عطر آریا", "09121234567", 12_000_000m),
            new PurchaseSupplierCardDto(Guid.NewGuid(), "شرکت شیشه و ملزومات پارس", "02155667788", 0m),
            new PurchaseSupplierCardDto(Guid.NewGuid(), "گالری رایحه شرق", "09159876543", -2_500_000m)
        ];
        ApplyFilter();
    }
}
