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
        new ShellPages(), new CommerceModule(), new InventoryModule(), new AiFragranceModule(), new TreasuryModule()
    ];

    internal static PageRegistry CreateRegistry(IEnumerable<IUIModule> modules)
    {
        var registry = new PageRegistry();
        foreach (var module in modules) module.RegisterPages(registry);
        registry.Seal();
        return registry;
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
            registry.RegisterPage(new("system/settings", "system", "تنظیمات ظاهری", "تم، تایپوگرافی و تراکم رابط",
                "Icon.Settings", typeof(SettingsViewModel), typeof(SettingsView), false, "تم اندازه فونت کاهش حرکت"));
        }
    }
}
