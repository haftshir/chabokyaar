using Chabokyaar.UI.Abstractions;
using Chabokyaar.UI.Models;
using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels.Treasury;
using Chabokyaar.UI.Views.Treasury;
using Microsoft.Extensions.DependencyInjection;

namespace Chabokyaar.UI.Modules;

internal sealed class TreasuryModule : IUIModule
{
    public string ModuleKey => "finance";
    public void RegisterServices(IServiceCollection services) { }
    public void RegisterPages(IPageRegistry registry)
    {
        registry.RegisterModule(new("finance", "خزانه", "Icon.Treasury", 40, "treasury-dashboard"));
        registry.RegisterPage(new("finance/treasury-dashboard", "finance", "داشبورد خزانه", "مانده و عملیات اخیر", "Icon.Treasury", typeof(TreasuryDashboardViewModel), typeof(TreasuryDashboardView)));
        registry.RegisterPage(new("finance/treasury-accounts", "finance", "منابع خزانه", "صندوق، بانک، کارت‌خوان و درگاه", "Icon.Treasury", typeof(TreasuryAccountsViewModel), typeof(TreasuryAccountsView)));
        registry.RegisterPage(new("finance/treasury-ledger", "finance", "کاردکس خزانه", "گردش append-only منابع", "Icon.Treasury", typeof(TreasuryLedgerViewModel), typeof(TreasuryLedgerView)));
        registry.RegisterPage(new("finance/treasury-transfers", "finance", "انتقال وجه", "انتقال بدون کارمزد بین منابع", "Icon.Treasury", typeof(TreasuryTransfersViewModel), typeof(TreasuryTransfersView)));
        registry.RegisterPage(new("finance/treasury-receipts-payments", "finance", "دریافت و پرداخت پایه", "ثبت عملیات نقدی", "Icon.Treasury", typeof(TreasuryReceiptsPaymentsViewModel), typeof(TreasuryReceiptsPaymentsView)));
    }
}
