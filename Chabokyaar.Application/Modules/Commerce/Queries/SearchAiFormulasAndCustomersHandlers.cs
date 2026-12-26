using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.Catalog.Ports;
using Chabokyaar.Application.Modules.Commerce.Commands;
using Chabokyaar.Application.Modules.Commerce.DTOs;
using Chabokyaar.Application.Modules.Commerce.Ports;
using Chabokyaar.Application.Modules.Commerce.Services;
using Chabokyaar.Application.Modules.Inventory.Ports;

namespace Chabokyaar.Application.Modules.Commerce.Queries;

public sealed class SearchAiFormulasQueryHandler(
    IAiFormulaCatalogReader formulaReader,
    ICatalogRepository catalogRepository,
    IInventoryRepository inventoryRepository,
    ICommerceSettingsReader settingsReader)
    : IQueryHandler<SearchAiFormulasQuery, IReadOnlyList<AiFormulaDto>>
{
    public async Task<IReadOnlyList<AiFormulaDto>> HandleAsync(
        SearchAiFormulasQuery query,
        CancellationToken cancellationToken)
    {
        var formulas = await formulaReader.GetAllAsync(cancellationToken);
        var catalog = await catalogRepository.ReadAsync(cancellationToken);
        var inventory = await inventoryRepository.ReadAsync(cancellationToken);
        var settings = await settingsReader.ReadAsync(cancellationToken);
        var warehouseId = SalesPricingHelper.ResolveSaleWarehouseId(inventory, settings);

        var bottle = catalog.Items.FirstOrDefault(i => i.Id == query.BottleCatalogItemId);
        var bottleVolume = bottle?.Specification.BottleVolumeMl ?? 50m;
        var targetEssenceGrams = Math.Max(5m, Math.Round(bottleVolume * 0.5m, 0, MidpointRounding.AwayFromZero));
        var search = SalesPricingHelper.NormalizePersian(query.SearchTerm);

        return formulas
            .Where(f => string.IsNullOrEmpty(search)
                || SalesPricingHelper.NormalizePersian(f.Title).Contains(search, StringComparison.OrdinalIgnoreCase)
                || SalesPricingHelper.NormalizePersian(f.Description).Contains(search, StringComparison.OrdinalIgnoreCase))
            .Select(f =>
            {
                var ingredients = f.Ingredients.Select(ing =>
                {
                    var item = catalog.Items.FirstOrDefault(i => i.Id == ing.CatalogItemId);
                    var grams = Math.Max(1m, Math.Round((targetEssenceGrams * ing.WeightPercent) / 100m, 1));
                    var available = item is null ? 0m : SalesPricingHelper.GetAvailableStock(inventory, warehouseId, item.Id);
                    return new AiFormulaIngredientDto(
                        ing.CatalogItemId,
                        item?.Title ?? "اسانس نامشخص",
                        ing.Quality,
                        ing.WeightPercent,
                        grams,
                        available,
                        item is not null && available >= grams);
                }).ToList();

                return new AiFormulaDto(
                    f.Id,
                    f.Title,
                    f.Description,
                    ingredients,
                    ingredients.All(i => i.HasSufficientStock));
            })
            .ToList();
    }
}

public sealed class SearchSalesCustomersQueryHandler(ISalesCustomerRepository customers)
    : IQueryHandler<SearchSalesCustomersQuery, IReadOnlyList<SalesCustomerCardDto>>
{
    public Task<IReadOnlyList<SalesCustomerCardDto>> HandleAsync(
        SearchSalesCustomersQuery query,
        CancellationToken cancellationToken) =>
        customers.SearchAsync(query.SearchTerm, query.Limit, cancellationToken);
}

public sealed class QuickCreateCustomerCommandHandler(ISalesCustomerRepository customers)
    : ICommandHandler<QuickCreateCustomerCommand, SalesResult<SalesCustomerCardDto>>
{
    public async Task<SalesResult<SalesCustomerCardDto>> HandleAsync(
        QuickCreateCustomerCommand command,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.FullName))
            return SalesResult<SalesCustomerCardDto>.Failure("Commerce.InvalidCustomerName", "نام و نام خانوادگی شخص الزامی است.");

        var created = await customers.AddAsync(command.FullName.Trim(), command.PhoneNumber?.Trim(), cancellationToken);
        return SalesResult<SalesCustomerCardDto>.Success(created);
    }
}
