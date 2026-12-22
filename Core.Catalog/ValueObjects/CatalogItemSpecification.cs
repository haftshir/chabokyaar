using Core.Catalog.Exceptions;

namespace Core.Catalog.ValueObjects;

public enum CatalogItemKind { Other, Perfume, Essence, Bottle, Fixative, PremadeBlend }

public enum PerfumeEdition { Original = 1, Company }

public sealed record CatalogItemSpecification
{
    private CatalogItemSpecification(CatalogItemKind kind, CatalogUnit unit)
    {
        CatalogQuantity.ValidateUnit(unit);
        Kind = kind;
        Unit = unit;
    }

    public CatalogItemKind Kind { get; }
    public CatalogUnit Unit { get; private init; }
    public Guid? FragranceProfileId { get; private init; }
    public PerfumeEdition? Edition { get; private init; }
    public decimal? BottleVolumeMl { get; private init; }
    public string? EssenceQuality { get; private init; }
    public Guid? BlendFormulaId { get; private init; }
    public Guid? ProductProfileId { get; private init; }
    public string? Scent { get; private init; }
    public string? PackageType { get; private init; }
    public string? FixativeName { get; private init; }
    public string? FixativeBrand { get; private init; }
    public string? FixativeType { get; private init; }

    public static CatalogItemSpecification Other(CatalogUnit unit) => new(CatalogItemKind.Other, unit);

    public static CatalogItemSpecification ProductVariant(Guid profileId, decimal? volumeMl,
        string? scent = null, string? packageType = null)
    {
        if (profileId == Guid.Empty)
            throw new CatalogDomainException("پروفایل محصول لازم است.", "CATALOG_PRODUCT_PROFILE_REQUIRED");
        return new(CatalogItemKind.Other, CatalogUnit.Counted)
        {
            ProductProfileId = profileId,
            BottleVolumeMl = volumeMl.HasValue ? RequireVolume(volumeMl.Value) : null,
            Scent = OptionalText(scent),
            PackageType = OptionalText(packageType)
        };
    }

    public static CatalogItemSpecification Perfume(Guid profileId, PerfumeEdition edition, decimal bottleVolumeMl)
    {
        if (edition is not (PerfumeEdition.Original or PerfumeEdition.Company))
            throw new CatalogDomainException("نوع ادکلن باید اورجینال یا شرکتی باشد.", "CATALOG_INVALID_PERFUME_EDITION");
        return new(CatalogItemKind.Perfume, CatalogUnit.Counted)
        {
            FragranceProfileId = RequireProfile(profileId),
            Edition = edition,
            BottleVolumeMl = RequireVolume(bottleVolumeMl)
        };
    }

    public static CatalogItemSpecification Essence(Guid profileId, string quality)
    {
        if (string.IsNullOrWhiteSpace(quality))
            throw new CatalogDomainException("کیفیت اسانس لازم است.", "CATALOG_ESSENCE_QUALITY_REQUIRED");
        return new(CatalogItemKind.Essence, CatalogUnit.Milliliter)
        {
            FragranceProfileId = RequireProfile(profileId),
            EssenceQuality = quality.Trim()
        };
    }

    public static CatalogItemSpecification Bottle(decimal bottleVolumeMl) =>
        new(CatalogItemKind.Bottle, CatalogUnit.Counted) { BottleVolumeMl = RequireVolume(bottleVolumeMl) };

    public static CatalogItemSpecification Fixative(string name, string brand, string type) =>
        new(CatalogItemKind.Fixative, CatalogUnit.Milliliter)
        {
            FixativeName = RequireFixativeText(name),
            FixativeBrand = RequireFixativeText(brand),
            FixativeType = RequireFixativeText(type)
        };

    public static CatalogItemSpecification PremadeBlend(Guid formulaId, CatalogUnit unit)
    {
        if (formulaId == Guid.Empty)
            throw new CatalogDomainException("فرمول ترکیب پیش‌ساخته لازم است.", "CATALOG_BLEND_FORMULA_REQUIRED");
        return new(CatalogItemKind.PremadeBlend, unit) { BlendFormulaId = formulaId };
    }

    internal CatalogItemSpecification WithUnit(CatalogUnit unit)
    {
        CatalogQuantity.ValidateUnit(unit);
        if (unit != Unit && (ProductProfileId.HasValue || Kind is not (CatalogItemKind.Other or CatalogItemKind.PremadeBlend)))
            throw new CatalogDomainException("واحد با نوع قلم سازگار نیست.", "CATALOG_UNIT_KIND_MISMATCH");
        return this with { Unit = unit };
    }

    private static Guid RequireProfile(Guid id) => id != Guid.Empty
        ? id
        : throw new CatalogDomainException("پروفایل مرجع عطر لازم است.", "CATALOG_FRAGRANCE_PROFILE_REQUIRED");

    private static string? OptionalText(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string RequireFixativeText(string value) => OptionalText(value)
        ?? throw new CatalogDomainException("نام، برند و نوع فیکساتور لازم است.", "CATALOG_FIXATIVE_DETAILS_REQUIRED");

    private static decimal RequireVolume(decimal volume)
    {
        if (volume <= 0)
            throw new CatalogDomainException("حجم ظرف باید بیشتر از صفر باشد.", "CATALOG_INVALID_BOTTLE_VOLUME");
        return volume;
    }
}
