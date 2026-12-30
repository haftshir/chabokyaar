using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.Catalog.DTOs;
using Chabokyaar.Application.Modules.Catalog.Services;
using Chabokyaar.Application.Modules.Inventory.DTOs;
using Chabokyaar.Application.Modules.Inventory.Ports;
using Core.SharedKernel;

namespace Chabokyaar.Application.Modules.Catalog.Commands;

public sealed record SetReplacementPriceCommand(Guid ProductId, decimal PriceRials);

public sealed class SetReplacementPriceCommandHandler(ICatalogInventoryTransaction transaction)
    : ICommandHandler<SetReplacementPriceCommand, InventoryResult<CatalogItemDto>>
{
    public Task<InventoryResult<CatalogItemDto>> HandleAsync(
        SetReplacementPriceCommand command, CancellationToken cancellationToken = default)
    {
        if (command.PriceRials < 0)
            return Task.FromResult(new InventoryResult<CatalogItemDto>(null,
                new("CATALOG_NEGATIVE_REPLACEMENT_PRICE", "قیمت جایگزینی نمی‌تواند منفی باشد.")));

        return transaction.ExecuteAsync((catalog, inventory) =>
        {
            var item = catalog.Items.FirstOrDefault(entry => entry.Id == command.ProductId);
            if (item is null)
                return (catalog, inventory, new InventoryResult<CatalogItemDto>(null,
                    new("CATALOG_ITEM_NOT_FOUND", "کالا پیدا نشد.")));

            var updated = item.WithReplacementPrice(Money.FromRials(command.PriceRials), DateTimeOffset.UtcNow);
            var next = catalog with { Items = catalog.Items.Replace(item, updated) };
            return (next, inventory, new InventoryResult<CatalogItemDto>(CatalogWorkflows.Describe(next, updated)));
        }, cancellationToken);
    }
}
