using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Commerce.Commands;
using Chabokyaar.Application.Modules.Commerce.DTOs;
using Chabokyaar.Application.Modules.Commerce.Queries;
using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels.Commerce;
using Chabokyaar.UI.Views.Commerce;
using Microsoft.Extensions.DependencyInjection;

namespace Chabokyaar.UI.Modules;

internal sealed class CommerceModule : Chabokyaar.UI.Abstractions.IUIModule
{
    public string ModuleKey => CommerceRoutes.Module;

    public void RegisterServices(IServiceCollection services)
    {
        services.AddTransient<Func<Guid, Action<AiFormulaDto>, AiFormulaPickerViewModel>>(sp =>
            (bottleId, accept) => new AiFormulaPickerViewModel(
                bottleId,
                sp.GetRequiredService<IQueryHandler<SearchAiFormulasQuery, IReadOnlyList<AiFormulaDto>>>(),
                accept));

        services.AddTransient<Func<SalesCatalogGroup, Action<SalesInvoiceLineInputDto>, SalesCatalogPickerViewModel>>(sp =>
            (group, accept) => new SalesCatalogPickerViewModel(
                group,
                sp.GetRequiredService<IQueryHandler<SearchSalesCatalogQuery, PagedResult<SalesCatalogCardDto>>>(),
                sp.GetRequiredService<IQueryHandler<GetSalesBottlesQuery, IReadOnlyList<SalesBottleOptionDto>>>(),
                sp.GetRequiredService<IQueryHandler<CalculatePerfumeSalePreviewQuery, SalesResult<SalesPerfumePreviewDto>>>(),
                sp.GetRequiredService<IInteractionService>(),
                accept));

        services.AddTransient<Func<Action<SalesInvoiceLineInputDto>, CustomBlendBuilderViewModel>>(sp =>
            accept => new CustomBlendBuilderViewModel(
                sp.GetRequiredService<IQueryHandler<GetSalesBottlesQuery, IReadOnlyList<SalesBottleOptionDto>>>(),
                sp.GetRequiredService<IQueryHandler<SearchSalesCatalogQuery, PagedResult<SalesCatalogCardDto>>>(),
                sp.GetRequiredService<IQueryHandler<CalculateCustomBlendPreviewQuery, SalesResult<CustomBlendPreviewDto>>>(),
                sp.GetRequiredService<IInteractionService>(),
                sp.GetRequiredService<Func<Guid, Action<AiFormulaDto>, AiFormulaPickerViewModel>>(),
                accept));

        services.AddTransient<Func<SalesCatalogGroup, Action<SalesInvoiceLineInputDto>, StandardItemPickerViewModel>>(sp =>
            (group, accept) => new StandardItemPickerViewModel(
                group,
                sp.GetRequiredService<IQueryHandler<SearchSalesCatalogQuery, PagedResult<SalesCatalogCardDto>>>(),
                accept));

        services.AddTransient<Func<Action<SalesCustomerCardDto>, SalesCustomerPickerViewModel>>(sp =>
            accept => new SalesCustomerPickerViewModel(
                sp.GetRequiredService<IQueryHandler<SearchSalesCustomersQuery, IReadOnlyList<SalesCustomerCardDto>>>(),
                sp.GetRequiredService<ICommandHandler<QuickCreateCustomerCommand, SalesResult<SalesCustomerCardDto>>>(),
                accept));
    }

    public void RegisterPages(IPageRegistry registry)
    {
        registry.RegisterModule(new(ModuleKey, "عملیات", "Icon.Grid", 10, CommerceRoutes.SalesNewPage));
        registry.RegisterPage(new(
            CommerceRoutes.SalesNew, ModuleKey, "ثبت فاکتور فروش", "فروش حضوری عطر، ادکلن و ترکیب دست‌ساز",
            "Icon.Sales", typeof(SalesInvoiceViewModel), typeof(SalesInvoiceView),
            SearchKeywords: "فروش فاکتور پوز عطر دست ساز ادکلن"));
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
