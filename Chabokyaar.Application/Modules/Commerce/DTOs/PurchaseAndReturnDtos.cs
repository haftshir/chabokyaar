using Chabokyaar.Application.Modules.Treasury.DTOs;
using Core.Catalog.ValueObjects;
using Core.Commerce.Entities;

namespace Chabokyaar.Application.Modules.Commerce.DTOs;

public enum PurchasePaymentMethodKind
{
    Pos = 1,
    Cash = 2,
    CardToCard = 3,
    BankTransfer = 4,
    PayableCheque = 5
}

public sealed record PurchaseWarehouseOptionDto(
    Guid WarehouseId,
    string Code,
    string Name,
    bool IsDefaultPurchase);

public sealed record PurchaseTreasuryAccountOptionDto(
    Guid ResourceId,
    TreasuryResourceKind Kind,
    string Title,
    decimal BalanceRials,
    bool IsDefault);

public sealed record PurchaseBootstrapDto(
    string SuggestedInvoiceNumber,
    DateOnly InvoiceDate,
    Guid? DefaultPurchaseWarehouseId,
    IReadOnlyList<PurchaseWarehouseOptionDto> Warehouses,
    IReadOnlyList<PurchaseTreasuryAccountOptionDto> TreasuryAccounts);

public sealed record PurchaseCatalogItemDto(
    Guid CatalogItemId,
    string Title,
    string BrandName,
    CatalogItemKind CategoryKind,
    string UnitTitle,
    string? QualityGrade,
    decimal CurrentStockQuantity,
    decimal ReplacementPriceRials,
    bool IsActive);

public sealed record PurchaseSupplierCardDto(
    Guid PartyId,
    string FullName,
    string? PhoneNumber,
    decimal PreviousDebtRials);

public sealed record PurchaseLineInputDto(
    Guid CatalogItemId,
    string Title,
    string UnitTitle,
    string? QualityGrade,
    decimal Quantity,
    decimal UnitPurchasePriceRials,
    decimal? OptionalReplacementPriceRials,
    Guid? DestinationWarehouseId);

public sealed record PurchasePaymentLineDto(
    PurchasePaymentMethodKind Kind,
    Guid? ResourceId,
    decimal AmountRials,
    string? ChequeNumber = null,
    DateOnly? ChequeDueDate = null);

public sealed record PurchaseDraftDto(
    Guid DraftId,
    string InvoiceNumber,
    DateOnly InvoiceDate,
    Guid? SupplierPartyId,
    string? SupplierName,
    IReadOnlyList<PurchaseLineInputDto> Lines,
    DateTimeOffset SavedAt);

public sealed record PurchaseInvoiceSummaryDto(
    decimal TotalPayableRials,
    decimal CashOrBankPaidRials,
    decimal PayableChequeRials,
    decimal CreditRemainingRials,
    decimal ExcessDebtPaymentRials,
    decimal NewSupplierDebtRials);

public sealed record FinalizedPurchaseDto(
    Guid InvoiceId,
    string InvoiceNumber,
    string SupplierName,
    PurchaseInvoiceSummaryDto Summary,
    IReadOnlyList<Guid> InventoryMovementIds,
    IReadOnlyList<Guid> TreasuryEntryIds,
    Guid JournalEntryId,
    DateTimeOffset ConfirmedAt);

public sealed record ReturnSourceLineDto(
    Guid SourceLineId,
    Guid CatalogItemId,
    string ItemTitle,
    string UnitTitle,
    decimal OriginalQuantity,
    decimal PreviouslyReturnedQuantity,
    decimal RemainingReturnableQuantity,
    decimal UnitPriceRials,
    decimal LineTotalRials,
    bool IsFragranceBlend);

public sealed record ReturnInvoiceDetailDto(
    Guid InvoiceId,
    string InvoiceNumber,
    InvoiceKind Kind,
    InvoiceStatus Status,
    Guid PartyId,
    string PartyName,
    bool IsWalkIn,
    DateOnly InvoiceDate,
    decimal SubtotalRials,
    decimal DiscountAmountRials,
    decimal TaxAmountRials,
    decimal TotalPayableRials,
    bool HasUnclearedCheque,
    IReadOnlyList<ReturnSourceLineDto> Lines);

public sealed record ReturnLineInputDto(
    Guid SourceLineId,
    decimal ReturnedQuantity,
    ReturnLineDisposition Disposition,
    bool IsFragranceBlend = false);

public sealed record InvoiceReturnResultDto(
    Guid ReturnDocumentId,
    Guid SourceInvoiceId,
    ReturnScope Scope,
    decimal TotalNetRefundRials,
    decimal CashOrBankRefundedRials,
    decimal BalanceAdjustmentRials,
    ReturnSettlementMode SettlementMode,
    IReadOnlyList<Guid> InventoryMovementIds,
    IReadOnlyList<Guid> TreasuryEntryIds,
    Guid JournalEntryId,
    DateTimeOffset ReturnedOn);
