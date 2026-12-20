using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.Platform.DTOs;
using Chabokyaar.Application.Modules.Platform.Ports;
using Chabokyaar.Application.Modules.Platform.Services;
namespace Chabokyaar.Application.Modules.Platform.Queries;
public sealed class GetStartupStatusQueryHandler(StartupService startup, PlatformWorkflowGate gate) : IQueryHandler<GetStartupStatusQuery, StartupStatusDto>
{ public Task<StartupStatusDto> HandleAsync(GetStartupStatusQuery query, CancellationToken token = default) => gate.RunAsync<StartupStatusDto>(() => startup.ReadAsync(token), token); }
public sealed class GetCurrentSessionQueryHandler(ICurrentUserSession session, PlatformWorkflowGate gate) : IQueryHandler<GetCurrentSessionQuery, CurrentSessionDto?>
{ public Task<CurrentSessionDto?> HandleAsync(GetCurrentSessionQuery query, CancellationToken token = default) => gate.RunAsync<CurrentSessionDto?>(() => Task.FromResult(session.Current), token); }
public sealed class GetPlatformDashboardQueryHandler(ICurrentUserSession session, IAppConfigurationStore configurations, IBusinessProfileRepository profiles, IBusinessLogoStore logos, ICatalogProductCountReader catalog, PlatformWorkflowGate gate) : IQueryHandler<GetPlatformDashboardQuery, PlatformDashboardDto>
{
    public Task<PlatformDashboardDto> HandleAsync(GetPlatformDashboardQuery query, CancellationToken token = default) => gate.RunAsync<PlatformDashboardDto>(async () => { if (session.Current is null) return new(null, null, null, false, new("PLT.SIGN_IN_REQUIRED", "برای مشاهدهٔ داشبورد وارد شوید.")); var profile = await profiles.GetAsync(token); var config = await configurations.LoadAsync(token); var logo = config?.Logo is { } reference ? await logos.GetAsync(reference, token) : null; var count = await catalog.CountAsync(token); return new(profile?.Name, logo, count, count == 0, null); }, token);
}
