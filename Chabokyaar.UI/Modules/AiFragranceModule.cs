using Chabokyaar.UI.Abstractions;
using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels.AiFragrance;
using Chabokyaar.UI.Views.AiFragrance;
using Microsoft.Extensions.DependencyInjection;

namespace Chabokyaar.UI.Modules;

internal sealed class AiFragranceModule : IUIModule
{
    public string ModuleKey => "ai-fragrance";

    public void RegisterServices(IServiceCollection services)
    {
        services.AddTransient<AtelierDashboardViewModel>();
        services.AddTransient<SmartProposalViewModel>();
        services.AddTransient<BlendWorkbenchViewModel>();
        services.AddTransient<PerfumeShowcaseViewModel>();
        services.AddTransient<PerfumeProfileDetailViewModel>();
        services.AddTransient<CustomerFormulasViewModel>();
        services.AddTransient<WorkshopSettingsViewModel>();
    }

    public void RegisterPages(IPageRegistry registry)
    {
        registry.RegisterModule(new(
            Key: "ai-fragrance",
            Title: "آتلیهٔ عطر",
            IconResourceKey: "Icon.Perfume",
            Order: 25,
            DefaultPageKey: "dashboard"));

        registry.RegisterPage(new(
            RouteKey: "ai-fragrance/dashboard",
            ModuleKey: "ai-fragrance",
            Title: "پیشخوان آتلیه عطر",
            Subtitle: "وضعیت اسانس‌ها، ویترین مرجع و فرمول‌های مشتریان",
            IconResourceKey: "Icon.Sparkles",
            ViewModelType: typeof(AtelierDashboardViewModel),
            ViewType: typeof(AtelierDashboardView),
            ShowInSidebar: true,
            SearchKeywords: "پیشخوان آتلیه عطر هوش مصنوعی فرمول"));

        registry.RegisterPage(new(
            RouteKey: "ai-fragrance/wizard",
            ModuleKey: "ai-fragrance",
            Title: "پیشنهاد هوشمند عطر",
            Subtitle: "پیشنهاد ترکیب اختصاصی بر اساس سلیقه مشتری و موجودی",
            IconResourceKey: "Icon.Sparkles",
            ViewModelType: typeof(SmartProposalViewModel),
            ViewType: typeof(SmartProposalView),
            ShowInSidebar: true,
            SearchKeywords: "پیشنهاد هوشمند عطر ترکیب سلیقه"));

        registry.RegisterPage(new(
            RouteKey: "ai-fragrance/workbench",
            ModuleKey: "ai-fragrance",
            Title: "میز ترازو و ترکیب دستی",
            Subtitle: "تنظیم دقیق درصد اسانس‌ها و تحلیل زنده شخصیت رایحه",
            IconResourceKey: "Icon.Essence",
            ViewModelType: typeof(BlendWorkbenchViewModel),
            ViewType: typeof(BlendWorkbenchView),
            ShowInSidebar: true,
            SearchKeywords: "ترازو ترکیب دستی اسانس فیکساتور"));

        registry.RegisterPage(new(
            RouteKey: "ai-fragrance/catalog",
            ModuleKey: "ai-fragrance",
            Title: "ویترین عطرها و برندها",
            Subtitle: "جستجو در بانک مرجع و ساخت ترکیب مشابه",
            IconResourceKey: "Icon.Catalog",
            ViewModelType: typeof(PerfumeShowcaseViewModel),
            ViewType: typeof(PerfumeShowcaseView),
            ShowInSidebar: true,
            SearchKeywords: "ویترین عطر برند نت آکورد"));

        registry.RegisterPage(new(
            RouteKey: "ai-fragrance/perfume-detail",
            ModuleKey: "ai-fragrance",
            Title: "شناسنامه عطر و ساخت مشابه",
            Subtitle: "تحلیل هرم نت‌ها، موقعیت‌ها و فرمول‌های هم‌خانواده",
            IconResourceKey: "Icon.Perfume",
            ViewModelType: typeof(PerfumeProfileDetailViewModel),
            ViewType: typeof(PerfumeProfileDetailView),
            ShowInSidebar: false,
            SearchKeywords: "شناسنامه عطر مشابه هرم نت"));

        registry.RegisterPage(new(
            RouteKey: "ai-fragrance/formulas",
            ModuleKey: "ai-fragrance",
            Title: "دفترچه فرمول‌های مشتریان",
            Subtitle: "مدیریت فرمول‌های اختصاصی و شارژ مجدد شیشه",
            IconResourceKey: "Icon.Bottle",
            ViewModelType: typeof(CustomerFormulasViewModel),
            ViewType: typeof(CustomerFormulasView),
            ShowInSidebar: true,
            SearchKeywords: "فرمول مشتری شارژ مجدد شیشه"));

        registry.RegisterPage(new(
            RouteKey: "ai-fragrance/settings",
            ModuleKey: "ai-fragrance",
            Title: "تنظیمات کارگاه",
            Subtitle: "پیش‌فرض‌های شیشه، غلظت، ترازو و سبک پیشنهاددهی",
            IconResourceKey: "Icon.Settings",
            ViewModelType: typeof(WorkshopSettingsViewModel),
            ViewType: typeof(WorkshopSettingsView),
            ShowInSidebar: true,
            SearchKeywords: "تنظیمات کارگاه شیشه غلظت"));
    }
}
