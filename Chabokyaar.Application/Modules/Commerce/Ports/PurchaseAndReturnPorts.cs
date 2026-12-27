using Chabokyaar.Application.Modules.Commerce.Commands;
using Chabokyaar.Application.Modules.Commerce.DTOs;
using Core.Commerce.Entities;

namespace Chabokyaar.Application.Modules.Commerce.Ports;

public interface IPurchaseSupplierRepository
{
    Task<IReadOnlyList<PurchaseSupplierCardDto>> SearchAsync(string? searchTerm, int limit, CancellationToken cancellationToken);
    Task<PurchaseSupplierCardDto?> FindByIdAsync(Guid partyId, CancellationToken cancellationToken);
    Task<PurchaseSupplierCardDto> AddAsync(string fullName, string phoneNumber, CancellationToken cancellationToken);
    Task UpdateDebtAsync(Guid partyId, decimal deltaDebtRials, CancellationToken cancellationToken);
}

public interface IPurchaseDraftRepository
{
    Task SaveAsync(PurchaseDraftDto draft, CancellationToken cancellationToken);
    Task<PurchaseDraftDto?> GetLatestAsync(CancellationToken cancellationToken);
}

public sealed record StoredCommerceInvoice(
    Invoice Invoice,
    string InvoiceNumber,
    DateOnly InvoiceDate,
    bool HasUnclearedCheque,
    IReadOnlyDictionary<Guid, bool> FragranceBlendLineFlags,
    IReadOnlyDictionary<Guid, decimal> ReturnedQuantitiesByLine);

public interface ICommerceInvoiceStore
{
    Task<StoredCommerceInvoice?> FindByIdAsync(Guid invoiceId, CancellationToken cancellationToken);
    Task SaveAsync(StoredCommerceInvoice storedInvoice, CancellationToken cancellationToken);
    Task RecordReturnAsync(Guid invoiceId, InvoiceReturn returnDocument, CancellationToken cancellationToken);
}

public interface IPurchaseAndReturnOrchestrator
{
    Task<SalesResult<FinalizedPurchaseDto>> FinalizePurchaseAsync(
        FinalizePurchaseInvoiceCommand command,
        CancellationToken cancellationToken);

    Task<SalesResult<InvoiceReturnResultDto>> RecordPartialReturnAsync(
        RecordPartialReturnCommand command,
        CancellationToken cancellationToken);

    Task<SalesResult<InvoiceReturnResultDto>> RecordFullReturnAsync(
        RecordFullReturnCommand command,
        CancellationToken cancellationToken);
}
