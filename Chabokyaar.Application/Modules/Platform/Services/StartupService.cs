using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Platform.DTOs;
using Chabokyaar.Application.Modules.Platform.Ports;
using Core.Platform.Enums;
using Core.Platform.ValueObjects;

namespace Chabokyaar.Application.Modules.Platform.Services;

public sealed class StartupService(
    IAppConfigurationStore configuration, IBootstrapState state, IPerfumeDatabaseHealthService database,
    IPocketBaseHealthService pocketBase)
{
    internal async Task<DependencyHealth> EnsureLocalServiceAsync(CancellationToken cancellationToken)
    {
        var settings = await configuration.LoadAsync(cancellationToken) ?? AppConfiguration.Defaults;
        return await pocketBase.EnsureRunningAsync(settings.PocketBaseDirectory, settings.PocketBaseAddress, cancellationToken);
    }

    internal async Task<StartupStatusDto> ReadAsync(CancellationToken cancellationToken)
    {
        var saved = await configuration.LoadAsync(cancellationToken);
        var path = saved?.FragranceDatabasePath ?? state.PendingFragranceDatabasePath
            ?? AppConfiguration.Defaults.FragranceDatabasePath;
        var health = await database.CheckAsync(path, cancellationToken);
        return Describe(saved is not null, path, health);
    }

    internal StartupStatusDto Describe(bool isRegistered, string path, DependencyHealth health)
    {
        var requirement = OnboardingState.FromConfigurationPresence(isRegistered)
            .GetStartupRequirement(health == DependencyHealth.Available);
        var destination = requirement switch
        {
            StartupRequirement.Onboarding => StartupDestination.Onboarding,
            StartupRequirement.SignIn => StartupDestination.SignIn,
            _ => StartupDestination.SelectFragranceDatabase
        };
        return new(isRegistered, path, health, destination, isRegistered ? null : state.Progress.NextStep);
    }

    internal static AppError DatabaseError(DependencyHealth health) => health == DependencyHealth.Missing
        ? new("PLT.FRAGRANCE_DATABASE_MISSING", "فایل پایگاه مرجع عطر پیدا نشد.", "مسیر فایل پایگاه مرجع را انتخاب کنید.")
        : new("PLT.FRAGRANCE_DATABASE_UNAVAILABLE", "پایگاه مرجع عطر قابل استفاده نیست.", "فایل سالمی را انتخاب کنید.");

    internal static AppError PocketBaseError() =>
        new("PLT.POCKETBASE_UNAVAILABLE", "سرویس محلی برنامه آماده نیست.", "دوباره تلاش کنید.");
}
