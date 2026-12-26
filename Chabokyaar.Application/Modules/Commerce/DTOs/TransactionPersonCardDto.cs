using Core.SharedKernel.Ids;

namespace Chabokyaar.Application.Modules.Commerce.DTOs;

public sealed record TransactionPersonCardDto(
    PartyId PersonId,
    string DisplayName,
    bool HasSales,
    bool HasPurchases,
    bool IsWalkIn);
