using Chabokyaar.Application.Common;
using Core.Commerce.Entities;
using Core.SharedKernel.Ids;

namespace Chabokyaar.Application.Modules.Commerce.Queries;

public sealed record GetTransactionHistoryQuery(
    PageRequest Page,
    DateOnly? From = null,
    DateOnly? To = null,
    InvoiceKind? Kind = null,
    PartyId? PersonId = null,
    InvoiceStatus? Status = null);
