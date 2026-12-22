using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Catalog.DTOs;
using Chabokyaar.Application.Modules.Catalog.Ports;
using Chabokyaar.Application.Modules.Catalog.Services;

namespace Chabokyaar.Application.Modules.Catalog.Queries;

public sealed record SearchReferenceFragrancesQuery(string? SearchTerm = null, int PageNumber = 1, int PageSize = 20);
public sealed record GetReferenceFragranceDetailsQuery(long Id);
public sealed record GetCatalogImageQuery(string ImageKey);
public sealed record GetCatalogCategoriesQuery;
public sealed record GetStoreCatalogItemsQuery(string? SearchTerm = null, Guid? CategoryId = null, string? Brand = null,
    int PageNumber = 1, int PageSize = 20);

public sealed class CatalogQueryHandlers(IReferenceFragranceReader reference, ICatalogImageReader images, ICatalogRepository repository) :
    IQueryHandler<SearchReferenceFragrancesQuery, PagedResult<ReferenceFragranceDto>>,
    IQueryHandler<GetReferenceFragranceDetailsQuery, ReferenceFragranceDetailsDto?>,
    IQueryHandler<GetCatalogImageQuery, byte[]?>,
    IQueryHandler<GetCatalogCategoriesQuery, IReadOnlyList<CatalogCategoryDto>>,
    IQueryHandler<GetStoreCatalogItemsQuery, PagedResult<CatalogItemDto>>
{
    public Task<PagedResult<ReferenceFragranceDto>> HandleAsync(SearchReferenceFragrancesQuery query, CancellationToken cancellationToken = default) =>
        reference.SearchAsync(query.SearchTerm, query.PageNumber, query.PageSize, cancellationToken);
    public Task<ReferenceFragranceDetailsDto?> HandleAsync(GetReferenceFragranceDetailsQuery query, CancellationToken cancellationToken = default) =>
        reference.DetailsAsync(query.Id, cancellationToken);
    public Task<byte[]?> HandleAsync(GetCatalogImageQuery query, CancellationToken cancellationToken = default) =>
        images.ReadAsync(query.ImageKey, cancellationToken);
    public Task<IReadOnlyList<CatalogCategoryDto>> HandleAsync(GetCatalogCategoriesQuery query, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<IReadOnlyList<CatalogCategoryDto>>(CatalogWorkflows.Categories.Categories.Select(category => new CatalogCategoryDto(category.Id, category.Title, category.ParentId)).ToArray());
    }
    public async Task<PagedResult<CatalogItemDto>> HandleAsync(GetStoreCatalogItemsQuery query, CancellationToken cancellationToken = default) =>
        CatalogWorkflows.Page(CatalogWorkflows.Filter(await repository.ReadAsync(cancellationToken), query.SearchTerm, query.CategoryId, query.Brand), query.PageNumber, query.PageSize);
}
