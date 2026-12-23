using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.Treasury.DTOs;
using Chabokyaar.Application.Modules.Treasury.Services;

namespace Chabokyaar.Application.Modules.Treasury.Commands;

public sealed class CompleteFinancialOnboardingCommandHandler(FinancialOnboardingWorkflows workflows)
    : ICommandHandler<CompleteFinancialOnboardingCommand, FinancialOnboardingResult<FinancialOnboardingResultDto>>
{
    public Task<FinancialOnboardingResult<FinancialOnboardingResultDto>> HandleAsync(CompleteFinancialOnboardingCommand command,
        CancellationToken cancellationToken = default) => workflows.CompleteAsync(command, cancellationToken);
}

public sealed class RegisterOpeningBalanceCommandHandler(FinancialOnboardingWorkflows workflows)
    : ICommandHandler<RegisterOpeningBalanceCommand, FinancialOnboardingResult<OpeningBalanceResultDto>>
{
    public Task<FinancialOnboardingResult<OpeningBalanceResultDto>> HandleAsync(RegisterOpeningBalanceCommand command,
        CancellationToken cancellationToken = default) => workflows.RegisterOpeningBalanceAsync(command, cancellationToken);
}
