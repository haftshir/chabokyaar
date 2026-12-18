namespace Core.Inventory.Enums;

public enum StockMovementKind
{
    Opening = 1,
    Purchase,
    Sale,
    Transfer,
    Loss,
    CountSurplus,
    CountShortage,
    CustomerReturn,
    SupplierReturn,
    Correction
}
