using System.Globalization;
using Core.Catalog.Entities;
using Core.Catalog.Exceptions;
using Core.Catalog.ValueObjects;
using Core.SharedKernel;

namespace Core.Catalog.Services;

public static class CatalogItemPolicy
{
    public static CatalogItem Create(string title, Guid categoryId, CatalogCategoryTree categories,
        CatalogItemSpecification specification, Money replacementPrice, IEnumerable<CatalogItem> existingItems,
        string? barcode = null)
    {
        var category = categories.RequireLeaf(categoryId);
        var items = existingItems.ToArray();
        if (FindEquivalent(specification, items) is not null)
            throw new CatalogDomainException("این محصول موجود است.", "CATALOG_DUPLICATE_ITEM");
        var activeItems = OtherActiveItems(items);
        var normalizedBarcode = NormalizeBarcode(barcode);
        EnsureBarcodeAvailable(normalizedBarcode, activeItems);
        return new(title, category, specification, NextCode(activeItems), normalizedBarcode, replacementPrice);
    }

    public static CatalogItem? FindEquivalent(CatalogItemSpecification specification, IEnumerable<CatalogItem> items) =>
        items.OrderByDescending(item => item.IsActive).FirstOrDefault(item => SameIdentity(specification, item.Specification));

    private static bool SameIdentity(CatalogItemSpecification left, CatalogItemSpecification right)
    {
        if (left.Kind != right.Kind || left.Unit != right.Unit)
            return false;
        return left.Kind switch
        {
            CatalogItemKind.Perfume => left.FragranceProfileId == right.FragranceProfileId &&
                left.Edition == right.Edition && left.BottleVolumeMl == right.BottleVolumeMl,
            CatalogItemKind.Essence => left.FragranceProfileId == right.FragranceProfileId && Equal(left.EssenceQuality, right.EssenceQuality),
            CatalogItemKind.Bottle => left.BottleVolumeMl == right.BottleVolumeMl,
            CatalogItemKind.Fixative => Equal(left.FixativeName, right.FixativeName) &&
                Equal(left.FixativeBrand, right.FixativeBrand) && Equal(left.FixativeType, right.FixativeType),
            CatalogItemKind.Other => left.ProductProfileId.HasValue && left.ProductProfileId == right.ProductProfileId &&
                left.BottleVolumeMl == right.BottleVolumeMl && Equal(left.Scent, right.Scent) && Equal(left.PackageType, right.PackageType),
            _ => false
        };
    }

    private static bool Equal(string? left, string? right) => string.Equals(left, right, StringComparison.OrdinalIgnoreCase);

    public static void Activate(CatalogItem item, IEnumerable<CatalogItem> existingItems,
        bool assignNewCodeIfTaken = false)
    {
        if (item.IsActive)
            return;

        var activeItems = OtherActiveItems(existingItems, item.Id);
        EnsureBarcodeAvailable(item.Barcode, activeItems);
        var code = item.Code;
        if (activeItems.Any(active => active.Code == code))
        {
            if (!assignNewCodeIfTaken)
                throw new CatalogDomainException("کد این قلم در اختیار قلم فعال دیگری است.", "CATALOG_CODE_IN_USE");
            code = NextCode(activeItems);
        }
        item.ActivateWithCode(code);
    }

    public static void ChangeBarcode(CatalogItem item, string? barcode, IEnumerable<CatalogItem> existingItems)
    {
        var normalized = NormalizeBarcode(barcode);
        if (item.IsActive)
            EnsureBarcodeAvailable(normalized, OtherActiveItems(existingItems, item.Id));
        item.SetBarcode(normalized);
    }

    public static IReadOnlyList<CatalogItem> FindByCode(string code, IEnumerable<CatalogItem> items)
    {
        var normalized = code.Trim();
        return Array.AsReadOnly(items.Where(item => item.Code == normalized)
            .OrderByDescending(item => item.IsActive).ToArray());
    }

    public static IReadOnlyList<CatalogItem> FindByBarcode(string barcode, IEnumerable<CatalogItem> items)
    {
        var normalized = NormalizeBarcode(barcode);
        return normalized is null ? [] : Array.AsReadOnly(items.Where(item => item.Barcode == normalized)
            .OrderByDescending(item => item.IsActive).ToArray());
    }

    private static CatalogItem[] OtherActiveItems(IEnumerable<CatalogItem> items, Guid? except = null) =>
        items.Where(item => item.IsActive && item.Id != except).ToArray();

    private static string NextCode(IEnumerable<CatalogItem> items)
    {
        var used = items.Select(item => item.Code).ToHashSet(StringComparer.Ordinal);
        for (long next = 0; ; next++)
        {
            var code = next.ToString(CultureInfo.InvariantCulture);
            if (!used.Contains(code))
                return code;
        }
    }

    private static string? NormalizeBarcode(string? barcode) =>
        string.IsNullOrWhiteSpace(barcode) ? null : barcode.Trim();

    private static void EnsureBarcodeAvailable(string? barcode, IEnumerable<CatalogItem> activeItems)
    {
        if (barcode is not null && activeItems.Any(item => item.Barcode == barcode))
            throw new CatalogDomainException("بارکد در اختیار قلم فعال دیگری است.", "CATALOG_BARCODE_IN_USE");
    }
}
