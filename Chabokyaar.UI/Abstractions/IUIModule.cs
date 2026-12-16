using Chabokyaar.UI.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Chabokyaar.UI.Abstractions;

public interface IUIModule
{
    string ModuleKey { get; }
    void RegisterServices(IServiceCollection services);
    void RegisterPages(IPageRegistry registry);
}
