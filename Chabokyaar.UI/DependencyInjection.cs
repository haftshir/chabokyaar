using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace Chabokyaar.UI;

/// <summary>
/// ثبت مستقل سرویس‌ها و ViewModelهای پوستهٔ برنامه (AppShell).
/// بدون وابستگی به زیرساخت خارجی یا دامین خاص؛ آمادهٔ توسعهٔ ماژولار.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddCoreUIServices(this IServiceCollection services)
    {
        services.AddSingleton<IDraftService, DraftService>();
        services.AddSingleton<IModuleEventBus, ModuleEventBus>();
        services.AddSingleton<CommandPaletteService>();
        return services;
    }

    public static IServiceCollection AddAppShellViewModels(this IServiceCollection services)
    {
        services.AddSingleton<MainViewModel>();
        services.AddSingleton<INavigationService>(sp => sp.GetRequiredService<MainViewModel>());

        services.AddSingleton<HubViewModel>();
        services.AddSingleton<DashboardViewModel>();
        services.AddTransient<SettingsViewModel>();

        return services;
    }
}
