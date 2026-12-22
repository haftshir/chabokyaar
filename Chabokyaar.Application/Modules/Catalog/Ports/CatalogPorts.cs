using System.Collections.Immutable;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Catalog.DTOs;
using Core.Catalog.Entities;

namespace Chabokyaar.Application.Modules.Catalog.Ports;

public sealed record CatalogState(ImmutableArray<FragranceProfile> Fragrances,
    ImmutableArray<ProductProfile> Products, ImmutableArray<CatalogItem> Items)
{
    public static CatalogState Empty { get; } = new([], [], []);
}

public interface ICatalogRepository
{
    Task<CatalogState> ReadAsync(CancellationToken token);
}

public interface IReferenceFragranceReader
{
    Task<PagedResult<ReferenceFragranceDto>> SearchAsync(string? searchTerm, int pageNumber, int pageSize, CancellationToken token);
    Task<ReferenceFragranceDetailsDto?> DetailsAsync(long id, CancellationToken token);
}

public interface ICatalogImageReader
{
    Task<byte[]?> ReadAsync(string imageKey, CancellationToken token);
}
