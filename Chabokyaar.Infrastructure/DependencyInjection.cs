using Microsoft.Extensions.DependencyInjection;

namespace Chabokyaar.Infrastructure;

/// <summary>
/// ⚠️ قفل معماری (STAGE 4 GATE):
/// هیچ Repository یا کد دیتابیسی نباید در این پروژه نوشته شود مگر اینکه ستون UI Sign-Off
/// برای آن فیچر در فایل .agent/state/FEATURES.md توسط کاربر تیک [x] خورده باشد.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddChabokyaarInfrastructure(this IServiceCollection services)
    {
        // فقط در Stage 4 (پس از تثبیت کامل Core + Application + UI) پیاده‌سازی‌های واقعی جایگزین InMemoryFakes می‌شوند.
        return services;
    }
}
