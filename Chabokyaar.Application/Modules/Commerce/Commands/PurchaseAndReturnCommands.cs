using Chabokyaar.Application.Modules.Commerce.DTOs;
using Core.Catalog.ValueObjects;
using Core.Commerce.Entities;

namespace Chabokyaar.Application.Modules.Commerce.Commands;

public sealed record SavePurchaseDraftCommand(
    Guid? DraftId,
    string InvoiceNumber,
    DateOnly InvoiceDate,
    Guid? SupplierPartyId,
    IReadOnlyList<PurchaseLineInputDto> Lines);

public sealed record QuickCreateSupplierCommand(
    string FullName,
    string PhoneNumber);

public sealed record QuickCreateCatalogItemForPurchaseCommand(
    CatalogItemKind CategoryKind,
    string Name,
    string BrandName,
    string? QualityGrade,
    decimal InitialQuantity,
    decimal UnitPurchasePriceRials,
    decimal? OptionalReplacementPriceRials,
    string? Barcode = null,
    decimal? VolumeMl = null,
    PerfumeEdition? Edition = null);

public sealed record FinalizePurchaseInvoiceCommand(
    string InvoiceNumber,
    DateOnly InvoiceDate,
    Guid SupplierPartyId,
    IReadOnlyList<PurchaseLineInputDto> Lines,
    IReadOnlyList<PurchasePaymentLineDto> Payments,
    bool AllowAdvancePrepayment = false);

public sealed record RecordPartialReturnCommand(
    Guid SourceInvoiceId,
    IReadOnlyList<ReturnLineInputDto> Lines,
    ReturnSettlementMode SettlementMode,
    decimal CashOrBankRefundedRials,
    Guid? RefundTreasuryResourceId = null);

public sealed record RecordFullReturnCommand(
    Guid SourceInvoiceId,
    IReadOnlyList<ReturnLineInputDto> Lines,
    ReturnSettlementMode SettlementMode,
    decimal CashOrBankRefundedRials,
    Guid? RefundTreasuryResourceId = null);
