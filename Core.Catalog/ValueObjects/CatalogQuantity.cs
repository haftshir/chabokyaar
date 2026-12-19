using Core.Catalog.Exceptions;

namespace Core.Catalog.ValueObjects;

public enum CatalogUnit
{
    Counted = 1,
    Milliliter
}

public sealed record CatalogQuantity
{
    public decimal Amount { get; }
    public CatalogUnit Unit { get; }

    public CatalogQuantity(decimal amount, CatalogUnit unit)
    {
        ValidateUnit(unit);
        if (amount < 0)
            throw new CatalogDomainException("مقدار نمی‌تواند منفی باشد.", "CATALOG_NEGATIVE_QUANTITY");
        if (unit == CatalogUnit.Counted && amount != decimal.Truncate(amount))
            throw new CatalogDomainException("مقدار قلم تعدادی باید عدد صحیح باشد.", "CATALOG_FRACTIONAL_COUNT");

        Unit = unit;
        Amount = unit == CatalogUnit.Milliliter
            ? decimal.Round(amount, 3, MidpointRounding.AwayFromZero)
            : amount;
    }

    internal static void ValidateUnit(CatalogUnit unit)
    {
        if (unit is not (CatalogUnit.Counted or CatalogUnit.Milliliter))
            throw new CatalogDomainException("واحد قلم باید تعداد یا میلی‌لیتر باشد.", "CATALOG_INVALID_UNIT");
    }
}
