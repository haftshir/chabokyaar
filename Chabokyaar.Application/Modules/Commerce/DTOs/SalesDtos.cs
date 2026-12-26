using System.Collections.Immutable;
using Chabokyaar.Application.Common;

namespace Chabokyaar.Application.Modules.Commerce.DTOs;

public enum SalesCatalogGroup
{
    Essence,
    Cologne,
    StandardItem,
    Bottle,
    Fixative
}

public enum SalesPaymentMethodKind
{
    Pos,
    Cash,
    CardToCard,
    Cheque,
    Transfer
}

public enum SalesLineKind
{
    PerfumeSingle,
    PerfumeCustomBlend,
    Cologne,
    StandardItem,
    BottleAndSupply
}

public sealed record SalesResult<T>(T? Value, AppError? Error = null)
{
    public bool IsSuccess => Error is null && Value is not null;
    public static SalesResult<T> Success(T value) => new(value, null);
    public static SalesResult<T> Failure(string code, string message) => new(default, new AppError(code, message));
}

public sealed record TaxRateOptionDto(Guid Id, string Title, decimal Percentage, bool IsDefault);

public sealed record SalesPaymentChannelDto(
    SalesPaymentMethodKind Kind,
    string Title,
    Guid? DefaultResourceId,
    string? ResourceTitle,
    bool IsEnabled,
    string? DisabledReason);

public sealed record SalesCustomerCardDto(
    Guid PartyId,
    string FullName,
    string? PhoneNumber,
    decimal AccountBalanceRials,
    bool IsWalkIn);

public sealed record SalesBootstrapDto(
    string NextInvoiceNumber,
    DateOnly Today,
    Guid DefaultSaleWarehouseId,
    string DefaultSaleWarehouseName,
    decimal DefaultProfitMarginPercent,
    IReadOnlyList<TaxRateOptionDto> TaxRates,
    IReadOnlyList<SalesPaymentChannelDto> PaymentChannels,
    SalesCustomerCardDto WalkInCustomer);

public sealed record SalesEssenceQualityDto(
    Guid CatalogItemId,
    string Quality,
    decimal AvailableGrams,
    decimal ReplacementPriceRials,
    decimal SalePricePerGramRials);

public sealed record SalesCatalogCardDto(
    Guid PrimaryCatalogItemId,
    long? ProfileId,
    string Title,
    string Brand,
    string FragranceFamily,
    SalesCatalogGroup Group,
    string? ImageKey,
    bool HasImage,
    decimal MinPriceRials,
    decimal TotalAvailableQuantity,
    IReadOnlyList<SalesEssenceQualityDto> Qualities,
    decimal? VolumeMl);

public sealed record SalesBottleOptionDto(
    Guid CatalogItemId,
    string Title,
    decimal VolumeMl,
    decimal ReplacementPriceRials,
    decimal AvailableCount);

public sealed record SalesConcentrationPriceDto(
    string Id,
    string Title,
    decimal Percentage,
    decimal RequiredEssenceGrams,
    decimal RequiredFixativeMl,
    decimal UnitPriceRials,
    bool IsAvailable,
    string? UnavailableReason);

public sealed record SalesPerfumePreviewDto(
    Guid EssenceItemId,
    Guid BottleItemId,
    string EssenceTitle,
    string Quality,
    decimal BottleVolumeMl,
    IReadOnlyList<SalesConcentrationPriceDto> Concentrations);

public sealed record CustomBlendIngredientInputDto(
    Guid CatalogItemId,
    string Quality,
    decimal Grams);

public sealed record CustomBlendIngredientPreviewDto(
    Guid CatalogItemId,
    string Title,
    string Quality,
    decimal Grams,
    decimal AvailableGrams,
    decimal UnitSalePriceRials,
    decimal LineSalePriceRials,
    bool HasSufficientStock);

public sealed record CustomBlendPreviewDto(
    Guid BottleItemId,
    string BottleTitle,
    decimal BottleVolumeMl,
    decimal TotalEssenceGrams,
    decimal FixativeMl,
    decimal UnitPriceRials,
    bool IsAvailable,
    IReadOnlyList<string> Warnings,
    IReadOnlyList<CustomBlendIngredientPreviewDto> Ingredients);

public sealed record AiFormulaIngredientDto(
    Guid CatalogItemId,
    string EssenceTitle,
    string Quality,
    decimal WeightPercent,
    decimal SuggestedGrams,
    decimal AvailableGrams,
    bool HasSufficientStock);

public sealed record AiFormulaDto(
    Guid Id,
    string Title,
    string Description,
    IReadOnlyList<AiFormulaIngredientDto> Ingredients,
    bool IsAvailable);

public sealed record SalesInvoiceLineInputDto(
    Guid CatalogItemId,
    string Title,
    string UnitTitle,
    decimal Quantity,
    decimal UnitPriceRials,
    SalesLineKind Kind,
    Guid? BottleCatalogItemId = null,
    decimal BottleCount = 0m,
    Guid? FixativeCatalogItemId = null,
    decimal FixativeMl = 0m,
    IReadOnlyList<CustomBlendIngredientInputDto>? BlendIngredients = null);

public sealed record SalesPaymentAllocationInputDto(
    SalesPaymentMethodKind Kind,
    Guid? ResourceId,
    decimal AmountRials);

public sealed record SalesInvoiceSummaryDto(
    decimal SubtotalRials,
    decimal TaxPercentage,
    decimal TaxAmountRials,
    decimal DiscountAmountRials,
    decimal TotalPayableRials,
    decimal PaidRials,
    decimal CreditRials);

public sealed record FinalizedSaleDto(
    Guid InvoiceId,
    string InvoiceNumber,
    string CustomerName,
    SalesInvoiceSummaryDto Summary,
    ImmutableArray<Guid> InventoryMovementIds,
    ImmutableArray<Guid> TreasuryEntryIds,
    Guid AccountingJournalId,
    DateTimeOffset ConfirmedAt);

public sealed record SalesDraftDto(
    Guid DraftId,
    string InvoiceNumber,
    DateOnly InvoiceDate,
    Guid CustomerPartyId,
    string CustomerName,
    ImmutableArray<SalesInvoiceLineInputDto> Lines,
    Guid? TaxRateId,
    decimal? DiscountFixedRials,
    decimal? DiscountPercent,
    DateTimeOffset SavedAt);
