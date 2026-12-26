using Chabokyaar.Application.Modules.Commerce.DTOs;

namespace Chabokyaar.Application.Modules.Commerce.Commands;

public sealed record QuickCreateCustomerCommand(
    string FullName,
    string? PhoneNumber = null);

public sealed record SaveSalesDraftCommand(
    Guid? DraftId,
    string InvoiceNumber,
    DateOnly InvoiceDate,
    Guid CustomerPartyId,
    IReadOnlyList<SalesInvoiceLineInputDto> Lines,
    Guid? TaxRateId = null,
    decimal? DiscountFixedRials = null,
    decimal? DiscountPercent = null);

public sealed record FinalizeSalesInvoiceCommand(
    Guid OperationId,
    string InvoiceNumber,
    DateOnly InvoiceDate,
    Guid CustomerPartyId,
    IReadOnlyList<SalesInvoiceLineInputDto> Lines,
    Guid TaxRateId,
    decimal? DiscountFixedRials,
    decimal? DiscountPercent,
    IReadOnlyList<SalesPaymentAllocationInputDto> Payments);
