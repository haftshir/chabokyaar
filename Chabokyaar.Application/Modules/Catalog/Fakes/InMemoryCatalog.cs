using System.Collections.Immutable;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Catalog.DTOs;
using Chabokyaar.Application.Modules.Catalog.Ports;
using Chabokyaar.Application.Modules.Catalog.Services;
using Chabokyaar.Application.Modules.Inventory.Fakes;
using Chabokyaar.Application.Modules.Inventory.Ports;
using Chabokyaar.Application.Modules.Platform.Ports;
using Core.Catalog.ValueObjects;
using Core.Inventory.Enums;

namespace Chabokyaar.Application.Modules.Catalog.Fakes;

public sealed class InMemoryCatalogRepository(IInventoryRepository repository) : ICatalogRepository, ICatalogInventoryTransaction
{
    public async Task<CatalogState> ReadAsync(CancellationToken token) => (await repository.ReadAsync(token)).Catalog;
    public Task<TResult> ExecuteAsync<TResult>(Func<CatalogState, InventoryState, (CatalogState Catalog, InventoryState Inventory, TResult Result)> operation, CancellationToken token) =>
        repository.WriteAsync(state =>
        {
            var (catalog, inventory, result) = operation(state.Catalog, state);
            return (inventory with { Catalog = catalog }, result);
        }, token);
}

public sealed class CatalogInventoryReader(ICatalogRepository repository, InMemoryInventoryOptions options) : IInventoryCatalogReader, ICatalogProductCountReader
{
    public async Task<InventoryItemsResult> ReadAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!options.CatalogAvailable) return new(false, []);
        var state = await repository.ReadAsync(cancellationToken);
        return new(true, state.Items.Select(item => new InventoryItemDto(item.Id, item.Title,
            item.Unit == CatalogUnit.Counted ? StockUnit.Counted : StockUnit.Weighed, item.ReplacementPrice.Rials / 10m,
            item.IsActive, item.Specification.Kind == CatalogItemKind.Essence)).ToImmutableArray());
    }
    public async Task<int?> CountAsync(CancellationToken token) => options.CatalogAvailable ? (await repository.ReadAsync(token)).Items.Length : null;
}

public sealed class InMemoryReferenceFragranceReader : IReferenceFragranceReader, ICatalogImageReader
{
    private static readonly ImmutableArray<ReferenceFragranceDetailsDto> Samples = new (string Name, string Brand)[]
    {
        ("ساواج", "Dior"), ("بلو د شنل", "Chanel"), ("عود وود", "Tom Ford"),
        ("باکارات رژ", "Maison Francis Kurkdjian"), ("اونتوس", "Creed"), ("لیبر", "Yves Saint Laurent")
    }.Select((sample, index) =>
    {
        long id = index + 1;
        return new ReferenceFragranceDetailsDto(new(id, sample.Name, sample.Brand, $"{sample.Brand}/{id}.jpg"), new(id, sample.Brand),
            new(), [new("چوب", NoteTier.Unspecified)], [new("چوبی")], []);
    }).ToImmutableArray();

    public Task<PagedResult<ReferenceFragranceDto>> SearchAsync(string? searchTerm, int pageNumber, int pageSize, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        return Task.FromResult(CatalogWorkflows.Page(Samples.Select(item => item.Summary).Where(item => string.IsNullOrWhiteSpace(searchTerm)
            || item.Name.Contains(searchTerm.Trim(), StringComparison.OrdinalIgnoreCase) || item.Brand.Contains(searchTerm.Trim(), StringComparison.OrdinalIgnoreCase)), pageNumber, pageSize));
    }
    public Task<ReferenceFragranceDetailsDto?> DetailsAsync(long id, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        return Task.FromResult(Samples.FirstOrDefault(item => item.Summary.Id == id));
    }
    public Task<byte[]?> ReadAsync(string imageKey, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        return Task.FromResult<byte[]?>(null);
    }
}
