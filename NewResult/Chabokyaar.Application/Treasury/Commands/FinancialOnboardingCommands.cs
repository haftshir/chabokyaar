using Chabokyaar.Application.Modules.Treasury.DTOs;

namespace Chabokyaar.Application.Modules.Treasury.Commands;

public sealed record CompleteFinancialOnboardingCommand(Guid OperationId, FinancialOnboardingInputDto Input);
public sealed record RegisterOpeningBalanceCommand(Guid ResourceId, TreasuryResourceKind ResourceKind,
    decimal AmountRials, Guid ReferenceId, DateOnly EntryDate);
