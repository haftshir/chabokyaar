using Chabokyaar.Application.Modules.Inventory.DTOs;

namespace Chabokyaar.UI.ViewModels.Inventory;

public partial class WarehouseManagementViewModel
{
    partial void LoadDesignData()
    {
        var general = new WarehouseDto(Guid.NewGuid(), "WH-001", "انبار مرکزی", "موجودی اصلی فروشگاه", true);
        var purchase = new WarehouseDto(Guid.NewGuid(), "WH-002", "انبار خرید", "دریافت سفارش‌های خرید", true);
        var old = new WarehouseDto(Guid.NewGuid(), "WH-003", "انبار قدیمی", null, false, false);

        SetWarehouses([general, purchase, old], new(general.Id, purchase.Id));
        Loaded = true;
    }
}
