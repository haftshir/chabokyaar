using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.Platform.Commands;
using Chabokyaar.Application.Modules.Platform.DTOs;
using Chabokyaar.Application.Modules.Platform.Fakes;
using Chabokyaar.Application.Modules.Platform.Ports;
using Chabokyaar.Application.Modules.Platform.Queries;
using Chabokyaar.Application.Modules.Platform.Services;

namespace Chabokyaar.Application;

/// <summary>
/// نقطهٔ ثبت UseCaseها (CQRS Handlers) و آداپتورهای InMemory برای فاز ۳ (UI Sandbox).
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddChabokyaarApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<PlatformWorkflowGate>();
        services.AddTransient<StartupService>();
        services.AddTransient<ICommandHandler<InitializePlatformCommand, InitializationResult>, InitializePlatformCommandHandler>();
        services.AddTransient<ICommandHandler<SelectFragranceDatabaseCommand, FragranceDatabaseSelectionResult>, SelectFragranceDatabaseCommandHandler>();
        services.AddTransient<ICommandHandler<CompleteOnboardingCommand, OnboardingResult>, CompleteOnboardingCommandHandler>();
        services.AddTransient<ICommandHandler<SignInWithPinCommand, SignInResult>, SignInWithPinCommandHandler>();
        services.AddTransient<ICommandHandler<SignOutCommand, SignOutResult>, SignOutCommandHandler>();
        services.AddTransient<IQueryHandler<GetStartupStatusQuery, StartupStatusDto>, GetStartupStatusQueryHandler>();
        services.AddTransient<IQueryHandler<GetCurrentSessionQuery, CurrentSessionDto?>, GetCurrentSessionQueryHandler>();
        services.AddTransient<IQueryHandler<GetPlatformDashboardQuery, PlatformDashboardDto>, GetPlatformDashboardQueryHandler>();
        return services;
    }

    public static IServiceCollection AddChabokyaarInMemoryFakes(this IServiceCollection services) =>
        AddChabokyaarInMemoryFakes(services, new InMemoryPlatformOptions());

    public static IServiceCollection AddChabokyaarInMemoryFakes(this IServiceCollection services, InMemoryPlatformOptions options)
    {
        services.TryAddSingleton(options);
        services.TryAddSingleton<IAppConfigurationStore, InMemoryAppConfigurationStore>();
        services.TryAddSingleton<IBootstrapState, InMemoryBootstrapState>();
        services.TryAddSingleton<IPerfumeDatabaseHealthService, InMemoryPerfumeDatabaseHealthService>();
        services.TryAddSingleton<IPocketBaseHealthService, InMemoryPocketBaseHealthService>();
        services.TryAddSingleton<IBusinessProfileRepository, InMemoryBusinessProfileRepository>();
        services.TryAddSingleton<IBusinessLogoStore, InMemoryBusinessLogoStore>();
        services.TryAddSingleton<IUserRepository, InMemoryUserRepository>();
        services.TryAddSingleton<IPinHasher, InMemoryPinHasher>();
        services.TryAddSingleton<ICurrentUserSession, InMemoryCurrentUserSession>();
        services.TryAddSingleton<ITreasuryOnboardingPort, InMemoryTreasuryOnboarding>();
        services.TryAddSingleton<IInventoryOnboardingPort, InMemoryInventoryOnboarding>();
        services.TryAddSingleton<IAccountingOnboardingPort, InMemoryAccountingOnboarding>();
        services.TryAddSingleton<ICatalogProductCountReader, InMemoryCatalogProductCountReader>();
        return services;
    }
}
