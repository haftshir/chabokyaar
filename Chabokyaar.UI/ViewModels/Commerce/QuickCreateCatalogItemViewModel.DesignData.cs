namespace Chabokyaar.UI.ViewModels.Commerce;

public sealed partial class QuickCreateCatalogItemViewModel
{
    private void LoadDesignData()
    {
        Name = "مام رول اکتیو ۵۰میل";
        BrandName = "Nivea";
        InitialQuantity = 24m;
        UnitPurchasePriceTomans = 85_000m;
        OptionalReplacementPriceTomans = 95_000m;
        SelectedWarehouse = Warehouses.FirstOrDefault();
    }
}
