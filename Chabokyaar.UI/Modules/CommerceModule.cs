using Chabokyaar.UI.Abstractions;
using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels.Commerce;
using Chabokyaar.UI.Views.Commerce;
using Microsoft.Extensions.DependencyInjection;

namespace Chabokyaar.UI.Modules;

internal sealed class CommerceModule : IUIModule
{
    public string ModuleKey => CommerceRoutes.Module;

    public void RegisterServices(IServiceCollection services)
    {
    }

    public void RegisterPages(IPageRegistry registry)
    {
        registry.RegisterModule(new(ModuleKey, "عملیات", "Icon.Grid", 10, CommerceRoutes.HistoryPage));
        registry.RegisterPage(new(
            CommerceRoutes.History, ModuleKey, "تاریخچهٔ خرید و فروش", "سوابق معاملات فروشگاه",
            "Icon.Clock", typeof(TransactionHistoryViewModel), typeof(TransactionHistoryView),
            SearchKeywords: "سوابق خرید فروش معامله تاریخچه"));
        registry.RegisterPage(new(
            CommerceRoutes.Details, ModuleKey, "اقلام معامله", "جزئیات سند",
            "Icon.Info", typeof(TransactionDetailsViewModel), typeof(TransactionDetailsView), ShowInSidebar: false));
        registry.RegisterPage(new(
            CommerceRoutes.PartialReturn, ModuleKey, "مرجوعی جزئی خرید یا فروش", "مرجوعی بخشی از سند",
            "Icon.Info", typeof(PartialTransactionReturnViewModel), typeof(PartialTransactionReturnView), ShowInSidebar: false));
    }
}
