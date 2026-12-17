using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.Platform.DTOs;
using Chabokyaar.Application.Modules.Platform.Ports;
using Chabokyaar.Application.Modules.Platform.Services;

namespace Chabokyaar.Application.Modules.Platform.Queries;

public sealed class GetStartupStatusQueryHandler(StartupService startup, PlatformWorkflowGate gate)
    : IQueryHandler<GetStartupStatusQuery, StartupStatusDto>
{
    public Task<StartupStatusDto> HandleAsync(GetStartupStatusQuery query, CancellationToken cancellationToken = default) =>
        gate.RunAsync(() => startup.ReadAsync(cancellationToken), cancellationToken);
}

public sealed class GetCurrentSessionQueryHandler(ICurrentUserSession session, PlatformWorkflowGate gate)
    : IQueryHandler<GetCurrentSessionQuery, CurrentSessionDto?>
{
    public Task<CurrentSessionDto?> HandleAsync(GetCurrentSessionQuery query, CancellationToken cancellationToken = default) =>
        gate.RunAsync(() => Task.FromResult(session.Current), cancellationToken);
}

public sealed class GetPlatformDashboardQueryHandler(
    ICurrentUserSession session, IAppConfigurationStore configurations, IBusinessProfileRepository profiles,
    IBusinessLogoStore logos, ICatalogProductCountReader catalog, PlatformWorkflowGate gate)
    : IQueryHandler<GetPlatformDashboardQuery, PlatformDashboardDto>
{
    public Task<PlatformDashboardDto> HandleAsync(
        GetPlatformDashboardQuery query, CancellationToken cancellationToken = default) =>
        gate.RunAsync(async () =>
        {
            if (session.Current is null)
                return new PlatformDashboardDto(null, null, null, false,
                    new("PLT.SIGN_IN_REQUIRED", "برای مشاهدهٔ داشبورد وارد شوید."));

            var business = await profiles.GetAsync(cancellationToken);
            var configuration = await configurations.LoadAsync(cancellationToken);
            var logo = configuration?.Logo is { } reference ? await logos.GetAsync(reference, cancellationToken) : null;
            var count = await catalog.CountAsync(cancellationToken);
            return new PlatformDashboardDto(business?.Name, logo, count, count == 0, null);
        }, cancellationToken);
}
