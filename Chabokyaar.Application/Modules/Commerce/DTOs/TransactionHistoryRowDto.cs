using Core.Commerce.Entities;
using Core.Commerce.ValueObjects;
using Core.SharedKernel.Ids;

namespace Chabokyaar.Application.Modules.Commerce.DTOs;

public sealed record TransactionHistoryRowDto(
    InvoiceId InvoiceId,
    PartyId PersonId,
    string PersonNameSnapshot,
    InvoiceKind Kind,
    DateOnly TransactionDate,
    decimal TotalRials,
    InvoiceStatus Status);
