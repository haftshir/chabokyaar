using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.Platform.Commands;
using Chabokyaar.Application.Modules.Platform.DTOs;
using Chabokyaar.Application.Modules.Platform.Fakes;
using Chabokyaar.Application.Modules.Platform.Ports;
using Chabokyaar.Application.Modules.Platform.Queries;
using Chabokyaar.Application.Modules.Platform.Services;
using IUIModule = Chabokyaar.UI.Abstractions.IUIModule;
using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels.Platform;
using Chabokyaar.UI.Views.Platform;
using Microsoft.Extensions.DependencyInjection;

namespace Chabokyaar.UI.Modules;

internal sealed class PlatformModule(InMemoryPlatformOptions options) : IUIModule
{
    public string ModuleKey => "platform";

    public void RegisterServices(IServiceCollection services)
    {
        services.AddSingleton(options);
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<PlatformWorkflowGate>();
        services.AddSingleton<StartupService>();
        services.AddSingleton<IAppConfigurationStore, InMemoryAppConfigurationStore>();
        services.AddSingleton<IBootstrapState, InMemoryBootstrapState>();
        services.AddSingleton<IPerfumeDatabaseHealthService, InMemoryPerfumeDatabaseHealthService>();
        services.AddSingleton<IPocketBaseHealthService, InMemoryPocketBaseHealthService>();
        services.AddSingleton<IBusinessProfileRepository, InMemoryBusinessProfileRepository>();
        services.AddSingleton<IBusinessLogoStore, InMemoryBusinessLogoStore>();
        services.AddSingleton<ITreasuryOnboardingPort, InMemoryTreasuryOnboarding>();
        services.AddSingleton<IInventoryOnboardingPort, InMemoryInventoryOnboarding>();
        services.AddSingleton<IAccountingOnboardingPort, InMemoryAccountingOnboarding>();
        services.AddSingleton<ICatalogProductCountReader, InMemoryCatalogProductCountReader>();
        services.AddSingleton<IUserRepository, InMemoryUserRepository>();
        services.AddSingleton<IPinHasher, InMemoryPinHasher>();
        services.AddSingleton<ICurrentUserSession, InMemoryCurrentUserSession>();
        services.AddSingleton<ICommandHandler<InitializePlatformCommand, InitializationResult>, InitializePlatformCommandHandler>();
        services.AddSingleton<ICommandHandler<SelectFragranceDatabaseCommand, FragranceDatabaseSelectionResult>, SelectFragranceDatabaseCommandHandler>();
        services.AddSingleton<ICommandHandler<CompleteOnboardingCommand, OnboardingResult>, CompleteOnboardingCommandHandler>();
        services.AddSingleton<ICommandHandler<SignInWithPinCommand, SignInResult>, SignInWithPinCommandHandler>();
        services.AddSingleton<ICommandHandler<SignOutCommand, SignOutResult>, SignOutCommandHandler>();
        services.AddSingleton<IQueryHandler<GetStartupStatusQuery, StartupStatusDto>, GetStartupStatusQueryHandler>();
        services.AddSingleton<IQueryHandler<GetCurrentSessionQuery, CurrentSessionDto?>, GetCurrentSessionQueryHandler>();
        services.AddSingleton<IQueryHandler<GetPlatformDashboardQuery, PlatformDashboardDto>, GetPlatformDashboardQueryHandler>();
    }

    public void RegisterPages(IPageRegistry registry)
    {
        registry.RegisterModule(new("platform", "کسب‌وکار", "Icon.Home", 5, "overview", ShowInSidebar: false));
        registry.RegisterPage(new("platform/overview", "platform", "داشبورد کسب‌وکار", "پروفایل کسب‌وکار و نشست فعلی",
            "Icon.Home", typeof(PlatformDashboardViewModel), typeof(PlatformDashboardView), ShowInSidebar: false));
    }
}
