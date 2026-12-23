using Chabokyaar.Application.Modules.Treasury.DTOs;

namespace Chabokyaar.Application.Modules.Treasury.Commands;

public sealed record SaveCashBoxCommand(CashBoxInputDto Input, Guid? Id = null);
public sealed record SaveBankAccountCommand(BankAccountInputDto Input, Guid? Id = null);
public sealed record SavePosTerminalCommand(TreasuryPosTerminalInputDto Input, Guid? Id = null);
public sealed record SavePaymentGatewayCommand(TreasuryPaymentGatewayInputDto Input, Guid? Id = null);
public sealed record SetTreasuryResourceActiveCommand(Guid ResourceId, TreasuryResourceKind Kind, bool IsActive);
public sealed record CreateTreasuryTransferCommand(CreateTreasuryTransferInputDto Input);
public sealed record CreateTreasuryReceiptCommand(CreateTreasuryReceiptInputDto Input);
public sealed record CreateTreasuryPaymentCommand(CreateTreasuryPaymentInputDto Input);
public sealed record ReverseTreasuryDocumentCommand(Guid OriginalDocumentId, string Reason);
