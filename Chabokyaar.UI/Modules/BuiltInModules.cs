using Chabokyaar.UI.Abstractions;
using Chabokyaar.UI.Models;
using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels;
using Chabokyaar.UI.Views;
using Microsoft.Extensions.DependencyInjection;

namespace Chabokyaar.UI.Modules;

internal static class BuiltInModules
{
    public static IEnumerable<IUIModule> All =>
    [
        new ShellPages(),
        new Section(new("analytics", "پایش و گزارش‌ها", "Icon.Dashboard", 10, "overview", InitiallyExpanded: true),
            new PageDescriptor("analytics/overview", "analytics", "داشبورد عملیاتی", "نمای شاخص‌ها و یادآوری‌ها",
                "Icon.Dashboard", typeof(DashboardViewModel), typeof(DashboardView)),
            Placeholder("analytics", "reports", "گزارش‌های تحلیلی", "Reports")),
        new Section(new("operations", "عملیات و سفارش‌ها", "Icon.Sales", 20, "orders", BadgeText: "۱۲", BadgeKind: "mint"),
            Placeholder("operations", "orders", "ثبت و مدیریت سفارش", "Sales", "۱۲", "mint"),
            Placeholder("operations", "customers", "مخاطبان و مشتریان", "Customers")),
        new Section(new("resources", "منابع و موجودی", "Icon.Warehouse", 30, "inventory-overview", BadgeText: "۳", BadgeKind: "warn"),
            Placeholder("resources", "inventory-overview", "نمای موجودی", "Inventory"),
            Placeholder("resources", "thresholds", "آستانه‌های هشدار", "Threshold", "۳", "warn"),
            Placeholder("resources", "catalog", "کاتالوگ اقلام", "Catalog")),
        new Section(new("finance", "مالی و تسویه", "Icon.Treasury", 40, "treasury-overview"),
            Placeholder("finance", "treasury-overview", "خزانه و حساب‌ها", "Treasury"),
            Placeholder("finance", "journals", "اسناد و دفاتر", "Journal"),
            Placeholder("finance", "commitments", "سررسیدها و تعهدات", "Cheque")),
        new Section(new("assistant", "دستیار هوشمند", "Icon.Sparkles", 50, "suggestions", BadgeText: "جدید", BadgeKind: "accent"),
            Placeholder("assistant", "suggestions", "پیشنهادهای هوشمند", "Sparkles"),
            Placeholder("assistant", "automations", "جریان‌های خودکار", "Lightning"))
    ];

    internal static PageRegistry CreateRegistry(IEnumerable<IUIModule> modules)
    {
        var registry = new PageRegistry();
        foreach (var module in modules) module.RegisterPages(registry);
        registry.Seal();
        return registry;
    }

    private static PageDescriptor Placeholder(string module, string page, string title, string icon,
        string? badge = null, string? kind = null)
        => new($"{module}/{page}", module, title, "این بخش هنوز آماده نیست.", $"Icon.{icon}",
            typeof(PlaceholderViewModel), typeof(PlaceholderView), BadgeText: badge, BadgeKind: kind);

    private sealed class Section(ModuleDescriptor module, params PageDescriptor[] pages) : IUIModule
    {
        public string ModuleKey => module.Key;
        public void RegisterServices(IServiceCollection services) { }
        public void RegisterPages(IPageRegistry registry)
        {
            registry.RegisterModule(module);
            foreach (var page in pages) registry.RegisterPage(page);
        }
    }

    private sealed class ShellPages : IUIModule
    {
        public string ModuleKey => "hub";
        public void RegisterServices(IServiceCollection services) { }
        public void RegisterPages(IPageRegistry registry)
        {
            registry.RegisterModule(new("hub", "خانه", "Icon.Home", 0, "hub", ShowInSidebar: false));
            registry.RegisterModule(new("system", "سیستم", "Icon.Settings", 60, "settings", ShowInSidebar: false));
            registry.RegisterPage(new("hub/hub", "hub", "پیشخوان هوشمند", "نمای کلی شاخص‌ها و ماژول‌ها",
                "Icon.Home", typeof(HubViewModel), typeof(HubView), false, "خانه"));
            registry.RegisterPage(new("system/settings", "system", "تنظیمات", "شخصی‌سازی تم، مقیاس تایپوگرافی و تراکم رابط",
                "Icon.Settings", typeof(SettingsViewModel), typeof(SettingsView), false, "تم اندازه فونت کاهش حرکت"));
        }
    }
}
