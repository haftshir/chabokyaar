using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.Treasury.DTOs;
using Chabokyaar.Application.Modules.Treasury.Services;

namespace Chabokyaar.Application.Modules.Treasury.Commands;

public sealed class SaveCashBoxCommandHandler(TreasuryOperationsWorkflow workflow) : ICommandHandler<SaveCashBoxCommand, TreasuryResult<TreasuryResourceDto>>
{
    public Task<TreasuryResult<TreasuryResourceDto>> HandleAsync(SaveCashBoxCommand command, CancellationToken cancellationToken = default) =>
        workflow.SaveCashBoxAsync(command, cancellationToken);
}
public sealed class SaveBankAccountCommandHandler(TreasuryOperationsWorkflow workflow) : ICommandHandler<SaveBankAccountCommand, TreasuryResult<TreasuryResourceDto>>
{
    public Task<TreasuryResult<TreasuryResourceDto>> HandleAsync(SaveBankAccountCommand command, CancellationToken cancellationToken = default) =>
        workflow.SaveBankAccountAsync(command, cancellationToken);
}
public sealed class SavePosTerminalCommandHandler(TreasuryOperationsWorkflow workflow) : ICommandHandler<SavePosTerminalCommand, TreasuryResult<TreasuryResourceDto>>
{
    public Task<TreasuryResult<TreasuryResourceDto>> HandleAsync(SavePosTerminalCommand command, CancellationToken cancellationToken = default) =>
        workflow.SavePosTerminalAsync(command, cancellationToken);
}
public sealed class SavePaymentGatewayCommandHandler(TreasuryOperationsWorkflow workflow) : ICommandHandler<SavePaymentGatewayCommand, TreasuryResult<TreasuryResourceDto>>
{
    public Task<TreasuryResult<TreasuryResourceDto>> HandleAsync(SavePaymentGatewayCommand command, CancellationToken cancellationToken = default) =>
        workflow.SavePaymentGatewayAsync(command, cancellationToken);
}
public sealed class SetTreasuryResourceActiveCommandHandler(TreasuryOperationsWorkflow workflow) : ICommandHandler<SetTreasuryResourceActiveCommand, TreasuryResult<TreasuryResourceDto>>
{
    public Task<TreasuryResult<TreasuryResourceDto>> HandleAsync(SetTreasuryResourceActiveCommand command, CancellationToken cancellationToken = default) =>
        workflow.SetActiveAsync(command, cancellationToken);
}
public sealed class CreateTreasuryTransferCommandHandler(TreasuryOperationsWorkflow workflow) : ICommandHandler<CreateTreasuryTransferCommand, TreasuryResult<TreasuryLedgerRowDto>>
{
    public Task<TreasuryResult<TreasuryLedgerRowDto>> HandleAsync(CreateTreasuryTransferCommand command, CancellationToken cancellationToken = default) =>
        workflow.CreateTransferAsync(command, cancellationToken);
}
public sealed class CreateTreasuryReceiptCommandHandler(TreasuryOperationsWorkflow workflow) : ICommandHandler<CreateTreasuryReceiptCommand, TreasuryResult<TreasuryLedgerRowDto>>
{
    public Task<TreasuryResult<TreasuryLedgerRowDto>> HandleAsync(CreateTreasuryReceiptCommand command, CancellationToken cancellationToken = default) =>
        workflow.CreateReceiptAsync(command, cancellationToken);
}
public sealed class CreateTreasuryPaymentCommandHandler(TreasuryOperationsWorkflow workflow) : ICommandHandler<CreateTreasuryPaymentCommand, TreasuryResult<TreasuryLedgerRowDto>>
{
    public Task<TreasuryResult<TreasuryLedgerRowDto>> HandleAsync(CreateTreasuryPaymentCommand command, CancellationToken cancellationToken = default) =>
        workflow.CreatePaymentAsync(command, cancellationToken);
}
public sealed class ReverseTreasuryDocumentCommandHandler(TreasuryOperationsWorkflow workflow) : ICommandHandler<ReverseTreasuryDocumentCommand, TreasuryResult<TreasuryLedgerRowDto>>
{
    public Task<TreasuryResult<TreasuryLedgerRowDto>> HandleAsync(ReverseTreasuryDocumentCommand command, CancellationToken cancellationToken = default) =>
        workflow.ReverseAsync(command, cancellationToken);
}
