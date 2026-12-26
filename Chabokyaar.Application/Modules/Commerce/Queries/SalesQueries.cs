using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Commerce.DTOs;

namespace Chabokyaar.Application.Modules.Commerce.Queries;

public sealed record GetSalesBootstrapQuery();

public sealed record SearchSalesCatalogQuery(
    SalesCatalogGroup Group,
    PageRequest Page,
    string? SearchTerm = null,
    string? Brand = null,
    string? FragranceFamily = null);

public sealed record GetSalesBottlesQuery();

public sealed record CalculatePerfumeSalePreviewQuery(
    Guid EssenceCatalogItemId,
    Guid BottleCatalogItemId,
    int Quantity = 1);

public sealed record CalculateCustomBlendPreviewQuery(
    Guid BottleCatalogItemId,
    IReadOnlyList<CustomBlendIngredientInputDto> Ingredients,
    bool FillWithFixative,
    int Quantity = 1);

public sealed record SearchAiFormulasQuery(
    Guid BottleCatalogItemId,
    string? SearchTerm = null);

public sealed record SearchSalesCustomersQuery(
    string? SearchTerm = null,
    int Limit = 25);
