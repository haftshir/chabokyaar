using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.Catalog.Ports;
using Chabokyaar.Application.Modules.Commerce.DTOs;
using Chabokyaar.Application.Modules.Commerce.Ports;
using Chabokyaar.Application.Modules.Commerce.Services;
using Chabokyaar.Application.Modules.Inventory.Ports;
using Core.Catalog.ValueObjects;
using Core.Commerce.Fragrance;

namespace Chabokyaar.Application.Modules.Commerce.Queries;

public sealed class CalculatePerfumeSalePreviewQueryHandler(
    ICatalogRepository catalogRepository,
    IInventoryRepository inventoryRepository,
    ICommerceSettingsReader settingsReader)
    : IQueryHandler<CalculatePerfumeSalePreviewQuery, SalesResult<SalesPerfumePreviewDto>>
{
    private static readonly (string Id, FragranceConcentration Concentration)[] ApprovedConcentrations =
    [
        ("edt", FragranceConcentration.EauDeToilette),
        ("parfum", FragranceConcentration.Parfum),
        ("edp", FragranceConcentration.EauDeParfum),
        ("extrait", FragranceConcentration.ExtraitEauDeParfum),
        ("pure", FragranceConcentration.PureEssence)
    ];

    public async Task<SalesResult<SalesPerfumePreviewDto>> HandleAsync(
        CalculatePerfumeSalePreviewQuery query,
        CancellationToken cancellationToken)
    {
        if (query.Quantity <= 0)
            return SalesResult<SalesPerfumePreviewDto>.Failure("Commerce.InvalidQuantity", "تعداد باید بزرگ‌تر از صفر باشد.");

        var catalog = await catalogRepository.ReadAsync(cancellationToken);
        var inventory = await inventoryRepository.ReadAsync(cancellationToken);
        var settings = await settingsReader.ReadAsync(cancellationToken);
        var warehouseId = SalesPricingHelper.ResolveSaleWarehouseId(inventory, settings);

        var essence = catalog.Items.FirstOrDefault(i => i.Id == query.EssenceCatalogItemId && i.IsActive);
        var bottle = catalog.Items.FirstOrDefault(i => i.Id == query.BottleCatalogItemId && i.IsActive);
        if (essence is null || bottle is null || bottle.Specification.BottleVolumeMl is not > 0m)
            return SalesResult<SalesPerfumePreviewDto>.Failure("Commerce.ItemNotFound", "اسانس یا شیشه انتخاب‌شده معتبر نیست.");

        var volumeMl = bottle.Specification.BottleVolumeMl.Value;
        var availableEssence = SalesPricingHelper.GetAvailableStock(inventory, warehouseId, essence.Id);
        var availableBottle = SalesPricingHelper.GetAvailableStock(inventory, warehouseId, bottle.Id);
        var margin = SalesPricingHelper.ResolveMarginPercent(essence, settings);

        var fixative = catalog.Items.FirstOrDefault(i => i.IsActive && i.Specification.Kind == CatalogItemKind.Fixative);
        var availableFixative = fixative is null ? 0m : SalesPricingHelper.GetAvailableStock(inventory, warehouseId, fixative.Id);

        var options = ApprovedConcentrations.Select(c =>
        {
            var batch = new FragranceBatch(volumeMl, c.Concentration, query.Quantity);
            var requiredEssencePerUnit = batch.EssenceVolumeMl / query.Quantity;
            var requiredFixativePerUnit = batch.FixativeVolumeMl / query.Quantity;
            var totalEssenceNeeded = batch.EssenceVolumeMl;
            var totalFixativeNeeded = batch.FixativeVolumeMl;

            string? reason = null;
            if (availableBottle < query.Quantity)
                reason = $"کمبود شیشه (موجود: {availableBottle:0})";
            else if (availableEssence < totalEssenceNeeded)
                reason = $"کمبود اسانس (نیاز: {totalEssenceNeeded:0.##} گرم، موجود: {availableEssence:0.##})";
            else if (totalFixativeNeeded > 0m && (fixative is null || availableFixative < totalFixativeNeeded))
                reason = $"کمبود محلول ادکلن‌ساز (نیاز: {totalFixativeNeeded:0.##} میل)";

            var unitPrice = SalePriceSuggestion.ForBlendBottle(
                bottle.ReplacementPrice,
                [new EssencePriceInput(requiredEssencePerUnit, essence.ReplacementPrice, margin)]).Rials;

            return new SalesConcentrationPriceDto(
                c.Id,
                $"{batch.ConcentrationTitle} ({(int)c.Concentration}٪)",
                (decimal)c.Concentration,
                requiredEssencePerUnit,
                requiredFixativePerUnit,
                unitPrice,
                reason is null,
                reason);
        }).ToList();

        return SalesResult<SalesPerfumePreviewDto>.Success(new SalesPerfumePreviewDto(
            essence.Id,
            bottle.Id,
            essence.Title,
            essence.Specification.EssenceQuality ?? "استاندارد",
            volumeMl,
            options));
    }
}

public sealed class CalculateCustomBlendPreviewQueryHandler(
    ICatalogRepository catalogRepository,
    IInventoryRepository inventoryRepository,
    ICommerceSettingsReader settingsReader)
    : IQueryHandler<CalculateCustomBlendPreviewQuery, SalesResult<CustomBlendPreviewDto>>
{
    public async Task<SalesResult<CustomBlendPreviewDto>> HandleAsync(
        CalculateCustomBlendPreviewQuery query,
        CancellationToken cancellationToken)
    {
        if (query.Quantity <= 0)
            return SalesResult<CustomBlendPreviewDto>.Failure("Commerce.InvalidQuantity", "تعداد باید بزرگ‌تر از صفر باشد.");

        var catalog = await catalogRepository.ReadAsync(cancellationToken);
        var inventory = await inventoryRepository.ReadAsync(cancellationToken);
        var settings = await settingsReader.ReadAsync(cancellationToken);
        var warehouseId = SalesPricingHelper.ResolveSaleWarehouseId(inventory, settings);

        var bottle = catalog.Items.FirstOrDefault(i => i.Id == query.BottleCatalogItemId && i.IsActive);
        if (bottle is null || bottle.Specification.BottleVolumeMl is not > 0m)
            return SalesResult<CustomBlendPreviewDto>.Failure("Commerce.BottleNotFound", "شیشه انتخاب‌شده معتبر نیست.");

        var warnings = new List<string>();
        var availableBottle = SalesPricingHelper.GetAvailableStock(inventory, warehouseId, bottle.Id);
        if (availableBottle < query.Quantity)
            warnings.Add($"موجودی شیشه {bottle.Title} کافی نیست (موجود: {availableBottle:0} عدد).");

        var ingredientsPreview = new List<CustomBlendIngredientPreviewDto>();
        decimal totalEssenceGrams = 0m;
        decimal essenceTotalSaleRials = 0m;

        foreach (var input in query.Ingredients)
        {
            if (input.Grams <= 0m)
            {
                warnings.Add("مقدار هر اسانس باید بزرگ‌تر از صفر باشد.");
                continue;
            }

            var item = catalog.Items.FirstOrDefault(i => i.Id == input.CatalogItemId && i.IsActive);
            if (item is null)
            {
                warnings.Add("یکی از اسانس‌های انتخاب‌شده در کاتالوگ یافت نشد.");
                continue;
            }

            var available = SalesPricingHelper.GetAvailableStock(inventory, warehouseId, item.Id);
            var unitSale = SalesPricingHelper.CalculateSaleUnitPriceRials(item, settings);
            var lineSale = Math.Round(unitSale * input.Grams, 0, MidpointRounding.AwayFromZero);
            var sufficient = available >= (input.Grams * query.Quantity);
            if (!sufficient)
                warnings.Add($"موجودی {item.Title} کافی نیست (نیاز: {input.Grams * query.Quantity:0.##}، موجود: {available:0.##}).");

            totalEssenceGrams += input.Grams;
            essenceTotalSaleRials += lineSale;
            ingredientsPreview.Add(new CustomBlendIngredientPreviewDto(
                item.Id,
                item.Title,
                item.Specification.EssenceQuality ?? input.Quality,
                input.Grams,
                available,
                unitSale,
                lineSale,
                sufficient));
        }

        var bottleVolume = bottle.Specification.BottleVolumeMl.Value;
        if (totalEssenceGrams > bottleVolume)
            warnings.Add($"مجموع اسانس‌ها ({totalEssenceGrams:0.##} گرم) از ظرفیت شیشه ({bottleVolume:0.##} میل) بیشتر است.");

        var fixativeMl = query.FillWithFixative ? Math.Max(0m, bottleVolume - totalEssenceGrams) : 0m;
        if (fixativeMl > 0m)
        {
            var fixative = catalog.Items.FirstOrDefault(i => i.IsActive && i.Specification.Kind == CatalogItemKind.Fixative);
            var availableFixative = fixative is null ? 0m : SalesPricingHelper.GetAvailableStock(inventory, warehouseId, fixative.Id);
            if (fixative is null || availableFixative < (fixativeMl * query.Quantity))
                warnings.Add($"موجودی محلول ادکلن‌ساز کافی نیست (نیاز: {fixativeMl * query.Quantity:0.##} میل).");
        }

        // فیکساتور طبق COM-R06 در مبلغ پرداختی مشتری اثری ندارد
        var unitPriceRials = essenceTotalSaleRials + bottle.ReplacementPrice.Rials;

        return SalesResult<CustomBlendPreviewDto>.Success(new CustomBlendPreviewDto(
            bottle.Id,
            bottle.Title,
            bottleVolume,
            totalEssenceGrams,
            fixativeMl,
            unitPriceRials,
            warnings.Count == 0 && ingredientsPreview.Count > 0,
            warnings,
            ingredientsPreview));
    }
}
