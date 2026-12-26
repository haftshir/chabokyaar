using Core.Commerce.Entities;
using Core.Commerce.ValueObjects;
using Core.SharedKernel.Ids;

namespace Chabokyaar.Application.Modules.Commerce.Ports;

public interface ITransactionHistoryReadRepository
{
    Task<IReadOnlyList<TransactionHistoryReadModel>> ReadAsync(CancellationToken cancellationToken);
}

public sealed record TransactionHistoryReadModel(
    InvoiceId InvoiceId,
    PartyId PersonId,
    string PersonNameSnapshot,
    InvoiceKind Kind,
    DateOnly TransactionDate,
    decimal TotalRials,
    InvoiceStatus Status,
    bool IsWalkIn = false);
