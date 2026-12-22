using System.Collections.Immutable;
using Core.Catalog.ValueObjects;

namespace Chabokyaar.Application.Modules.Catalog.DTOs;

public sealed record CatalogItemActiveInputDto(Guid ProductId, bool IsActive);

public sealed record ReferenceFragranceDto(long Id, string Name, string Brand, string? ImageKey);
public sealed record ReferenceFragranceDetailsDto(ReferenceFragranceDto Summary, FragranceSource Source,
    FragranceDetails Details, ImmutableArray<FragranceNote> Notes, ImmutableArray<FragranceAccord> Accords,
    ImmutableArray<SimilarFragrance> Similar);
public sealed record CatalogItemDto(Guid Id, string Code, string Name, string? Brand, Guid CategoryId,
    string Category, CatalogUnit Unit, decimal ReplacementPriceRials, bool IsActive, Guid? ProfileId, string? ImageKey);
public sealed record CatalogCategoryDto(Guid Id, string Name, Guid? ParentId);
public sealed record CatalogProfileInputDto(long? ReferenceId, string Name, string Brand, string? Model = null);
public sealed record CatalogVariantInputDto(Guid Id, string Title, Guid CategoryId, CatalogItemKind Kind,
    decimal? VolumeMl = null, PerfumeEdition? Edition = null, string? Quality = null,
    string? Scent = null, string? PackageType = null, string? FixativeType = null, string? Barcode = null);
