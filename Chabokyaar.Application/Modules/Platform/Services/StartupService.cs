using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Platform.DTOs;
using Chabokyaar.Application.Modules.Platform.Ports;
using Core.Platform.Enums;
using Core.Platform.ValueObjects;

namespace Chabokyaar.Application.Modules.Platform.Services;
public sealed class StartupService(IAppConfigurationStore configuration, IBootstrapState state,
    IPerfumeDatabaseHealthService database, IPocketBaseHealthService pocketBase, IUserRepository users)
{
    internal async Task<DependencyHealth> EnsureLocalServiceAsync(CancellationToken token)
    { var settings = await configuration.LoadAsync(token) ?? AppConfiguration.Defaults; return await pocketBase.EnsureRunningAsync(settings.PocketBaseDirectory, settings.PocketBaseAddress, token); }
    internal async Task<StartupStatusDto> ReadAsync(CancellationToken token)
    {
        var saved = await configuration.LoadAsync(token);
        var path = saved?.FragranceDatabasePath ?? state.PendingFragranceDatabasePath ?? AppConfiguration.Defaults.FragranceDatabasePath;
        var health = await database.CheckAsync(path, token);
        var requirement = OnboardingState.FromConfigurationPresence(saved is not null).GetStartupRequirement(health == DependencyHealth.Available);
        var destination = requirement switch { StartupRequirement.Onboarding => StartupDestination.Onboarding, StartupRequirement.SignIn => StartupDestination.SignIn, _ => StartupDestination.SelectFragranceDatabase };
        var defaultUsername = saved is null ? null : await users.GetDefaultUsernameAsync(token);
        return new(saved is not null, path, health, destination, saved is null ? state.Progress.NextStep : null, defaultUsername);
    }
    internal static AppError DatabaseError(DependencyHealth health) => health == DependencyHealth.Missing
        ? new("PLT.FRAGRANCE_DATABASE_MISSING", "فایل پایگاه مرجع عطر پیدا نشد.", "مسیر فایل پایگاه مرجع را انتخاب کنید.")
        : new("PLT.FRAGRANCE_DATABASE_UNAVAILABLE", "پایگاه مرجع عطر قابل استفاده نیست.", "فایل سالمی را انتخاب کنید.");
    internal static AppError PocketBaseError() => new("PLT.POCKETBASE_UNAVAILABLE", "سرویس محلی برنامه آماده نیست.", "دوباره تلاش کنید.");
}
