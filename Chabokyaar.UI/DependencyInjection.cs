using Chabokyaar.UI.Abstractions;
using Chabokyaar.UI.Modules;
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
        services.AddSingleton<ToastService>();
        services.AddSingleton<IToastService>(sp => sp.GetRequiredService<ToastService>());
        services.AddSingleton<InteractionService>();
        services.AddSingleton<IInteractionService>(sp => sp.GetRequiredService<InteractionService>());
        services.AddSingleton<IConfirmationService, ConfirmationService>();
        return services;
    }

    public static IServiceCollection AddAppShellViewModels(this IServiceCollection services, params IUIModule[] additionalModules)
    {
        services.AddSingleton<MainViewModel>();
        services.AddSingleton<INavigationService>(sp => sp.GetRequiredService<MainViewModel>());

        var modules = BuiltInModules.All.Concat(additionalModules).ToArray();
        foreach (var module in modules) module.RegisterServices(services);
        services.AddSingleton<IPageRegistry>(BuiltInModules.CreateRegistry(modules));

        return services;
    }
}
