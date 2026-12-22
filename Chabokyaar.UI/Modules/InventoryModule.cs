using Chabokyaar.UI.Abstractions;
using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels.Inventory;
using Chabokyaar.UI.Views.Inventory;
using Microsoft.Extensions.DependencyInjection;
namespace Chabokyaar.UI.Modules;
internal sealed class InventoryModule : IUIModule
{
    public string ModuleKey => "inventory";
    public void RegisterServices(IServiceCollection services) => services.AddSingleton<InitialStockSession>();
    public void RegisterPages(IPageRegistry registry)
    {
        registry.RegisterModule(new("inventory", "انبارداری", "Icon.Inventory", 20, "overview"));
        registry.RegisterPage(new("inventory/overview", "inventory", "موجودی کالا", "فهرست کالاهای فروشگاه", "Icon.Warehouse", typeof(InventoryOverviewViewModel), typeof(InventoryOverviewView)));
        registry.RegisterPage(new("inventory/entry", "inventory", "ثبت موجودی", "ثبت گروهی محصول و موجودی", "Icon.Inventory", typeof(StockEntryViewModel), typeof(StockEntryView)));
        registry.RegisterPage(new("inventory/warehouses", "inventory", "مدیریت انبار", "تعریف و تنظیم انبارها", "Icon.Warehouse", typeof(WarehouseManagementViewModel), typeof(WarehouseManagementView)));
        registry.RegisterPage(new("inventory/stocktaking", "inventory", "انبارگردانی", "شمارش و بازبینی موجودی", "Icon.CheckCircle", typeof(StocktakingViewModel), typeof(StocktakingView), CollapseSidebarOnEntry: true));
        registry.RegisterPage(new("inventory/ledger", "inventory", "کاردکس کالا", "گردش‌های قطعی کالا", "Icon.Inventory", typeof(StockLedgerViewModel), typeof(StockLedgerView)));
        registry.RegisterPage(new("inventory/replacement", "inventory", "ارزش جایگزینی", "گزارش خلاصه موجودی", "Icon.Dashboard", typeof(ReplacementReportViewModel), typeof(ReplacementReportView)));
        registry.RegisterPage(new("inventory/alerts", "inventory", "نیازمند توجه", "کمبود و اتمام موجودی", "Icon.Warning", typeof(InventoryAlertsViewModel), typeof(InventoryAlertsView)));
    }
}
