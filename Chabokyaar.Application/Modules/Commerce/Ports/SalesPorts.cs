using Chabokyaar.Application.Modules.Commerce.Commands;
using Chabokyaar.Application.Modules.Commerce.DTOs;
using Core.Accounting.Services;

namespace Chabokyaar.Application.Modules.Commerce.Ports;

public sealed record CommerceSettingsSnapshot(
    decimal DefaultProfitMarginPercent,
    IReadOnlyDictionary<Guid, decimal> CategoryProfitMargins,
    Guid? DefaultSaleWarehouseId,
    Guid? DefaultPurchaseWarehouseId);

public interface ICommerceSettingsReader
{
    Task<CommerceSettingsSnapshot> ReadAsync(CancellationToken cancellationToken);
}

public interface ITaxRateRepository
{
    Task<IReadOnlyList<TaxRateOptionDto>> GetAllAsync(CancellationToken cancellationToken);
    Task<TaxRateOptionDto?> FindByIdAsync(Guid id, CancellationToken cancellationToken);
}

public interface ISalesCustomerRepository
{
    Task<IReadOnlyList<SalesCustomerCardDto>> SearchAsync(string? searchTerm, int limit, CancellationToken cancellationToken);
    Task<SalesCustomerCardDto?> FindByIdAsync(Guid partyId, CancellationToken cancellationToken);
    Task<SalesCustomerCardDto> AddAsync(string fullName, string? phoneNumber, CancellationToken cancellationToken);
    Task UpdateBalanceAsync(Guid partyId, decimal deltaRials, CancellationToken cancellationToken);
}

public sealed record AiFormulaDefinition(
    Guid Id,
    string Title,
    string Description,
    IReadOnlyList<(Guid CatalogItemId, string Quality, decimal WeightPercent)> Ingredients);

public interface IAiFormulaCatalogReader
{
    Task<IReadOnlyList<AiFormulaDefinition>> GetAllAsync(CancellationToken cancellationToken);
}

public interface ISalesDraftRepository
{
    Task SaveAsync(SalesDraftDto draft, CancellationToken cancellationToken);
    Task<SalesDraftDto?> GetLatestAsync(CancellationToken cancellationToken);
}

public interface ICommerceAccountingPort
{
    Task<Guid> PostAutoEntryAsync(AutoPostingRequest request, CancellationToken cancellationToken);
}

public interface ICommerceTransactionOrchestrator
{
    Task<SalesResult<FinalizedSaleDto>> FinalizeSaleAsync(
        FinalizeSalesInvoiceCommand command,
        CancellationToken cancellationToken);
}
