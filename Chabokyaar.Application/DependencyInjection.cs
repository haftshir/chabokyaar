using Microsoft.Extensions.DependencyInjection;

namespace Chabokyaar.Application;

/// <summary>
/// نقطهٔ ثبت UseCaseها (CQRS Handlers) و آداپتورهای InMemory برای فاز ۳ (UI Sandbox).
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddChabokyaarApplication(this IServiceCollection services)
    {
        // در Stage 2 هر فیچر، CommandHandlerها و QueryHandlerهای آن ماژول در اینجا ثبت می‌شوند.
        return services;
    }

    public static IServiceCollection AddChabokyaarInMemoryFakes(this IServiceCollection services)
    {
        // در Stage 2 و 3 (تا پیش از تایید نهایی UI توسط کاربر)، InMemory...Repositoryها به صورت Singleton اینجا ثبت می‌شوند.
        return services;
    }
}
