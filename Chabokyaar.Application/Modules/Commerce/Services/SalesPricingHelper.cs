using Chabokyaar.Application.Modules.Catalog.Ports;
using Chabokyaar.Application.Modules.Commerce.DTOs;
using Chabokyaar.Application.Modules.Commerce.Ports;
using Chabokyaar.Application.Modules.Inventory.DTOs;
using Chabokyaar.Application.Modules.Inventory.Ports;
using Core.Catalog.Entities;
using Core.Catalog.ValueObjects;
using Core.Inventory.Enums;

namespace Chabokyaar.Application.Modules.Commerce.Services;

internal static class SalesPricingHelper
{
    public const string CustomerVirtualWarehouseCode = "SYS-CUSTOMER-VIRTUAL";
    public const string CustomerVirtualWarehouseName = "انبار مجازی مشتری";

    public static decimal ResolveMarginPercent(CatalogItem item, CommerceSettingsSnapshot settings) =>
        settings.CategoryProfitMargins.TryGetValue(item.CategoryId, out var margin)
            ? margin
            : settings.DefaultProfitMarginPercent;

    public static decimal CalculateSaleUnitPriceRials(CatalogItem item, CommerceSettingsSnapshot settings)
    {
        var margin = ResolveMarginPercent(item, settings);
        return Math.Round(item.ReplacementPrice.Rials * (1m + (margin / 100m)), 0, MidpointRounding.AwayFromZero);
    }

    public static Guid ResolveSaleWarehouseId(InventoryState inventory, CommerceSettingsSnapshot settings)
    {
        if (settings.DefaultSaleWarehouseId is { } configured && inventory.Warehouses.ContainsKey(configured))
            return configured;
        if (inventory.Defaults.GeneralId is { } general && inventory.Warehouses.ContainsKey(general))
            return general;
        return inventory.Warehouses.Values.FirstOrDefault(w => w.IsActive && w.Code != CustomerVirtualWarehouseCode)?.Id ?? Guid.Empty;
    }

    public static decimal GetAvailableStock(InventoryState inventory, Guid warehouseId, Guid productId)
    {
        if (warehouseId == Guid.Empty)
            return 0m;

        decimal balance = 0m;
        foreach (var posting in inventory.Postings)
        {
            if (posting.Line.ProductId != productId)
                continue;

            switch (posting.Operation)
            {
                case StockOperation.Opening or StockOperation.Purchase or StockOperation.Reverse
                    when posting.Line.WarehouseId == warehouseId:
                    balance += posting.Line.Quantity;
                    break;
                case StockOperation.Sale or StockOperation.Loss
                    when posting.Line.WarehouseId == warehouseId:
                    balance -= posting.Line.Quantity;
                    break;
                case StockOperation.Transfer:
                    if (posting.Line.WarehouseId == warehouseId)
                        balance -= posting.Line.Quantity;
                    if (posting.Line.DestinationId == warehouseId)
                        balance += posting.Line.Quantity;
                    break;
            }
        }
        return balance;
    }

    public static decimal GetWeightedAverageCostRials(InventoryState inventory, Guid productId, decimal fallbackRials)
    {
        decimal qty = 0m;
        decimal costValue = 0m;
        foreach (var posting in inventory.Postings)
        {
            if (posting.Line.ProductId != productId)
                continue;

            if (posting.Operation is StockOperation.Opening or StockOperation.Purchase && posting.Line.UnitCostTomans is { } unitTomans)
            {
                qty += posting.Line.Quantity;
                costValue += posting.Line.Quantity * (unitTomans * 10m);
            }
        }
        return qty > 0m ? Math.Round(costValue / qty, 0, MidpointRounding.AwayFromZero) : fallbackRials;
    }

    public static SalesCatalogGroup MapCatalogGroup(CatalogItemKind kind) => kind switch
    {
        CatalogItemKind.Essence => SalesCatalogGroup.Essence,
        CatalogItemKind.Perfume => SalesCatalogGroup.Cologne,
        CatalogItemKind.Bottle => SalesCatalogGroup.Bottle,
        CatalogItemKind.Fixative => SalesCatalogGroup.Fixative,
        _ => SalesCatalogGroup.StandardItem
    };

    public static Guid? GetProfileKey(CatalogItem item) =>
        item.Specification.FragranceProfileId ?? item.Specification.ProductProfileId;

    public static string ResolveBrand(CatalogItem item, CatalogState catalog)
    {
        if (item.Specification.FragranceProfileId is { } fid)
            return catalog.Fragrances.FirstOrDefault(f => f.Id == fid)?.Brand ?? "عمومی";
        if (item.Specification.ProductProfileId is { } pid)
            return catalog.Products.FirstOrDefault(p => p.Id == pid)?.Brand ?? "عمومی";
        return item.Specification.FixativeBrand ?? "عمومی";
    }

    public static string ResolveFamily(CatalogItem item, CatalogState catalog)
    {
        if (item.Specification.FragranceProfileId is not { } fid)
            return "سایر";
        var fragrance = catalog.Fragrances.FirstOrDefault(f => f.Id == fid);
        if (fragrance is null)
            return "سایر";
        return fragrance.Accords.FirstOrDefault()?.Name ?? "چوبی و معطر";
    }

    public static int QualityRank(string? quality) => quality?.Trim().ToUpperInvariant() switch
    {
        "A++" or "ممتاز" => 1,
        "A+" or "درجه یک" => 2,
        "A" => 3,
        "B" => 4,
        "C" => 5,
        _ => 9
    };

    public static string NormalizePersian(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return string.Empty;
        return input.Trim()
            .Replace('ي', 'ی')
            .Replace('ك', 'ک')
            .Replace('\u200c', ' ');
    }
}
