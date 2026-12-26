using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Catalog.Ports;
using Chabokyaar.Application.Modules.Commerce.DTOs;
using Chabokyaar.Application.Modules.Commerce.Ports;
using Chabokyaar.Application.Modules.Commerce.Services;
using Chabokyaar.Application.Modules.Inventory.Ports;
using Core.Catalog.ValueObjects;

namespace Chabokyaar.Application.Modules.Commerce.Queries;

public sealed class SearchSalesCatalogQueryHandler(
    ICatalogRepository catalogRepository,
    IInventoryRepository inventoryRepository,
    ICommerceSettingsReader settingsReader)
    : IQueryHandler<SearchSalesCatalogQuery, PagedResult<SalesCatalogCardDto>>
{
    public async Task<PagedResult<SalesCatalogCardDto>> HandleAsync(
        SearchSalesCatalogQuery query,
        CancellationToken cancellationToken)
    {
        var catalog = await catalogRepository.ReadAsync(cancellationToken);
        var inventory = await inventoryRepository.ReadAsync(cancellationToken);
        var settings = await settingsReader.ReadAsync(cancellationToken);
        var warehouseId = SalesPricingHelper.ResolveSaleWarehouseId(inventory, settings);

        var search = SalesPricingHelper.NormalizePersian(query.SearchTerm);
        var brandFilter = SalesPricingHelper.NormalizePersian(query.Brand);
        var familyFilter = SalesPricingHelper.NormalizePersian(query.FragranceFamily);

        var activeItems = catalog.Items
            .Where(item => item.IsActive && SalesPricingHelper.MapCatalogGroup(item.Specification.Kind) == query.Group)
            .ToList();

        var grouped = activeItems
            .GroupBy(item => SalesPricingHelper.GetProfileKey(item) is { } pid ? $"P:{pid}" : $"I:{item.Id}")
            .Select(group =>
            {
                var ordered = group
                    .OrderBy(i => SalesPricingHelper.QualityRank(i.Specification.EssenceQuality))
                    .ThenBy(i => i.Title, StringComparer.Ordinal)
                    .ToList();
                var primary = ordered[0];
                var profileKey = SalesPricingHelper.GetProfileKey(primary);
                var brand = SalesPricingHelper.ResolveBrand(primary, catalog);
                var family = SalesPricingHelper.ResolveFamily(primary, catalog);
                var hasImage = query.Group is SalesCatalogGroup.Essence or SalesCatalogGroup.Cologne;
                var imageKey = hasImage && primary.Specification.FragranceProfileId is { } fid ? $"fragrance/{fid}.jpg" : null;

                var qualities = ordered.Select(item =>
                {
                    var available = SalesPricingHelper.GetAvailableStock(inventory, warehouseId, item.Id);
                    var salePrice = SalesPricingHelper.CalculateSaleUnitPriceRials(item, settings);
                    return new SalesEssenceQualityDto(
                        item.Id,
                        item.Specification.EssenceQuality ?? item.Specification.Edition?.ToString() ?? "استاندارد",
                        available,
                        item.ReplacementPrice.Rials,
                        salePrice);
                }).ToList();

                return new SalesCatalogCardDto(
                    primary.Id,
                    null,
                    primary.Title,
                    brand,
                    family,
                    query.Group,
                    imageKey,
                    hasImage,
                    qualities.Min(q => q.SalePricePerGramRials),
                    qualities.Sum(q => q.AvailableGrams),
                    qualities,
                    primary.Specification.BottleVolumeMl);
            })
            .Where(card =>
                (string.IsNullOrEmpty(search)
                    || SalesPricingHelper.NormalizePersian(card.Title).Contains(search, StringComparison.OrdinalIgnoreCase)
                    || SalesPricingHelper.NormalizePersian(card.Brand).Contains(search, StringComparison.OrdinalIgnoreCase))
                && (string.IsNullOrEmpty(brandFilter) || SalesPricingHelper.NormalizePersian(card.Brand).Equals(brandFilter, StringComparison.OrdinalIgnoreCase))
                && (string.IsNullOrEmpty(familyFilter) || SalesPricingHelper.NormalizePersian(card.FragranceFamily).Contains(familyFilter, StringComparison.OrdinalIgnoreCase)))
            .OrderBy(card => card.Title, StringComparer.Ordinal)
            .ToList();

        var total = grouped.Count;
        var pageItems = grouped
            .Skip(query.Page.Skip)
            .Take(query.Page.PageSize)
            .ToList();

        return new PagedResult<SalesCatalogCardDto>(pageItems, total, query.Page.PageNumber, query.Page.PageSize);
    }
}

public sealed class GetSalesBottlesQueryHandler(
    ICatalogRepository catalogRepository,
    IInventoryRepository inventoryRepository,
    ICommerceSettingsReader settingsReader)
    : IQueryHandler<GetSalesBottlesQuery, IReadOnlyList<SalesBottleOptionDto>>
{
    public async Task<IReadOnlyList<SalesBottleOptionDto>> HandleAsync(
        GetSalesBottlesQuery query,
        CancellationToken cancellationToken)
    {
        var catalog = await catalogRepository.ReadAsync(cancellationToken);
        var inventory = await inventoryRepository.ReadAsync(cancellationToken);
        var settings = await settingsReader.ReadAsync(cancellationToken);
        var warehouseId = SalesPricingHelper.ResolveSaleWarehouseId(inventory, settings);

        return catalog.Items
            .Where(i => i.IsActive && i.Specification.Kind == CatalogItemKind.Bottle && i.Specification.BottleVolumeMl > 0)
            .OrderBy(i => i.Specification.BottleVolumeMl)
            .Select(i => new SalesBottleOptionDto(
                i.Id,
                i.Title,
                i.Specification.BottleVolumeMl ?? 0m,
                i.ReplacementPrice.Rials,
                SalesPricingHelper.GetAvailableStock(inventory, warehouseId, i.Id)))
            .ToList();
    }
}
