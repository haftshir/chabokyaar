namespace Chabokyaar.UI.ViewModels.Commerce;

public sealed partial class PurchaseLineEntryViewModel
{
    private void LoadDesignData()
    {
        Quantity = 100m;
        UnitPurchasePriceTomans = 45_000m;
        OptionalReplacementPriceTomans = 50_000m;
        QualityGrade = "A++";
        SelectedWarehouse = Warehouses.FirstOrDefault();
    }
}
