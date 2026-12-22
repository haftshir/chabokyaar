using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Catalog.DTOs;
using Chabokyaar.Application.Modules.Catalog.Ports;
using Core.Catalog.Entities;
using Core.Catalog.Exceptions;
using Core.Catalog.Services;
using Core.Catalog.ValueObjects;

namespace Chabokyaar.Application.Modules.Catalog.Services;

internal static class CatalogWorkflows
{
    internal static CatalogCategoryTree Categories { get; } = CatalogCategoryTree.CreateDefault();

    internal static (CatalogState State, CatalogItemSpecification Specification) Resolve(CatalogState state,
        CatalogProfileInputDto profile, CatalogVariantInputDto variant, ReferenceFragranceDetailsDto? reference)
    {
        if (variant.Kind is CatalogItemKind.Perfume or CatalogItemKind.Essence)
        {
            var fragrance = state.Fragrances.FirstOrDefault(item => profile.ReferenceId is long id
                ? item.Source?.ExternalProductId == id
                : item.Source is null && Equal(item.Name, profile.Name) && Equal(item.Brand, profile.Brand));
            if (fragrance is null)
            {
                fragrance = profile.ReferenceId is not null
                    ? reference is null ? throw new CatalogDomainException("عطر مرجع پیدا نشد.", "CATALOG_REFERENCE_NOT_FOUND")
                        : FragranceProfile.Import(reference.Summary.Name, reference.Summary.Brand, reference.Source, reference.Details, reference.Notes, reference.Accords, reference.Similar)
                    : FragranceProfile.CreateManual(profile.Name, profile.Brand);
                state = state with { Fragrances = state.Fragrances.Add(fragrance) };
            }
            return (state, variant.Kind == CatalogItemKind.Perfume
                ? CatalogItemSpecification.Perfume(fragrance.Id, variant.Edition ?? default, variant.VolumeMl ?? 0)
                : CatalogItemSpecification.Essence(fragrance.Id, variant.Quality ?? ""));
        }
        if (variant.Kind == CatalogItemKind.Other)
        {
            var product = state.Products.FirstOrDefault(item => item.Matches(profile.Name, profile.Brand, profile.Model ?? ""));
            if (product is null)
            {
                product = ProductProfile.Create(profile.Name, profile.Brand, profile.Model ?? "");
                state = state with { Products = state.Products.Add(product) };
            }
            return (state, CatalogItemSpecification.ProductVariant(product.Id, variant.VolumeMl, variant.Scent, variant.PackageType));
        }
        return (state, variant.Kind switch
        {
            CatalogItemKind.Bottle => CatalogItemSpecification.Bottle(variant.VolumeMl ?? 0),
            CatalogItemKind.Fixative => CatalogItemSpecification.Fixative(profile.Name, profile.Brand, variant.FixativeType ?? ""),
            _ => throw new CatalogDomainException("نوع قلم در ثبت گروهی مجاز نیست.", "CATALOG_KIND_UNSUPPORTED")
        });
    }

    internal static CatalogItem? Equivalent(CatalogState state, CatalogItemSpecification specification) => CatalogItemPolicy.FindEquivalent(specification, state.Items);
    internal static CatalogItemDto Describe(CatalogState state, CatalogItem item)
    {
        var spec = item.Specification;
        var fragrance = state.Fragrances.FirstOrDefault(profile => profile.Id == spec.FragranceProfileId);
        var product = state.Products.FirstOrDefault(profile => profile.Id == spec.ProductProfileId);
        return new(item.Id, item.Code, item.Title, fragrance?.Brand ?? product?.Brand ?? spec.FixativeBrand,
            item.CategoryId, Categories.RequireLeaf(item.CategoryId).Title, item.Unit, item.ReplacementPrice.Rials,
            item.IsActive, spec.FragranceProfileId ?? spec.ProductProfileId,
            fragrance?.Source is { } source ? $"{source.BrandName}/{source.ExternalProductId}.jpg" : null);
    }

    internal static IEnumerable<CatalogItemDto> Filter(CatalogState state, string? term, Guid? category, string? brand) =>
        state.Items.Select(item => Describe(state, item)).Where(item => (category is null || item.CategoryId == category)
            && (brand is null || Equal(item.Brand, brand)) && (string.IsNullOrWhiteSpace(term) || item.Code == term.Trim()
                || item.Name.Contains(term.Trim(), StringComparison.OrdinalIgnoreCase) || item.Brand?.Contains(term.Trim(), StringComparison.OrdinalIgnoreCase) == true))
            .OrderByDescending(item => item.IsActive).ThenBy(item => item.Name).ThenBy(item => item.Id);

    internal static PagedResult<T> Page<T>(IEnumerable<T> source, int pageNumber, int pageSize)
    {
        if (pageNumber < 1 || pageSize is < 1 or > 200) throw new ArgumentOutOfRangeException(nameof(pageNumber));
        var items = source.ToArray();
        return new(items.Skip((int)Math.Min((long)(pageNumber - 1) * pageSize, int.MaxValue)).Take(pageSize).ToArray(), items.Length, pageNumber, pageSize);
    }

    private static bool Equal(string? left, string? right) => string.Equals(left?.Trim(), right?.Trim(), StringComparison.OrdinalIgnoreCase);
}
