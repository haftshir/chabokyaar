using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.Treasury.DTOs;
using Chabokyaar.Application.Modules.Treasury.Services;

namespace Chabokyaar.Application.Modules.Treasury.Queries;

public sealed class GetFinancialOnboardingReadinessQueryHandler(FinancialOnboardingWorkflows workflows)
    : IQueryHandler<GetFinancialOnboardingReadinessQuery, FinancialOnboardingResult<FinancialOnboardingReadinessDto>>
{
    public Task<FinancialOnboardingResult<FinancialOnboardingReadinessDto>> HandleAsync(GetFinancialOnboardingReadinessQuery query,
        CancellationToken cancellationToken = default) => workflows.ReadinessAsync(cancellationToken);
}
